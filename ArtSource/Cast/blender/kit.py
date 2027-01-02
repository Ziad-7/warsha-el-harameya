"""Small modelling kit shared by the prop scripts. Blender 4.5, metres, Z up. Everything has thickness, bevelled edges, UVs and baked paint."""
import bpy,bmesh,math,os,numpy as np
from mathutils import Vector,Matrix
def reset(): bpy.ops.wm.read_factory_settings(use_empty=True);bpy.context.scene.unit_settings.system="METRIC"
def obj(name,bm,mat):
    m=bpy.data.meshes.new(name);bm.to_mesh(m);bm.free();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(mat);return o
def bevel(o,w,seg=2,angle=35):
    m=o.modifiers.new("Bevel","BEVEL");m.width=w;m.segments=seg;m.limit_method="ANGLE";m.angle_limit=math.radians(angle);m.harden_normals=False;return o
def solid(o,t,offset=-1.): m=o.modifiers.new("Solid","SOLIDIFY");m.thickness=t;m.offset=offset;return o
def sub(o,n=1): m=o.modifiers.new("Sub","SUBSURF");m.levels=m.render_levels=n;return o
def place(o,loc=(0,0,0),rot=(0,0,0)): o.matrix_world=Matrix.Translation(loc)@Matrix.Rotation(rot[2],4,"Z")@Matrix.Rotation(rot[1],4,"Y")@Matrix.Rotation(rot[0],4,"X");return o
def box(name,size,mat,loc=(0,0,0),rot=(0,0,0),b=.0005,seg=2):
    bm=bmesh.new();bmesh.ops.create_cube(bm,size=1);bmesh.ops.scale(bm,vec=size,verts=bm.verts);return place(bevel(obj(name,bm,mat),b,seg) if b else obj(name,bm,mat),loc,rot)
def cyl(name,r,h,mat,loc=(0,0,0),rot=(0,0,0),n=32,b=.0004,r2=None):
    bm=bmesh.new();bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=r,radius2=r if r2 is None else r2,depth=h);return place(bevel(obj(name,bm,mat),b,2) if b else obj(name,bm,mat),loc,rot)
def lathe(name,prof,mat,n=48,loc=(0,0,0),rot=(0,0,0)):
    """prof: (radius,height) pairs, turned around Z."""
    bm=bmesh.new();rings=[[bm.verts.new((r*math.cos(a),r*math.sin(a),z)) for a in (2*math.pi*i/n for i in range(n))] for r,z in prof]
    for p,q in zip(rings,rings[1:]):
        for i in range(n): bm.faces.new((p[i],p[(i+1)%n],q[(i+1)%n],q[i]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);return place(obj(name,bm,mat),loc,rot)
def sweep(name,path,prof,mat,closed=False,up=(0,0,1)):
    """Move a 2D profile (x across, y along `up`) along a path."""
    bm=bmesh.new();P=[Vector(p) for p in path];n=len(P);R=[];side_=None
    for i,p in enumerate(P):
        t=((P[(i+1)%n]-P[i-1]) if closed else (P[min(i+1,n-1)]-P[max(i-1,0)])).normalized();u=Vector(up(i) if callable(up) else up);s=t.cross(u);s=(s.normalized() if s.length>1e-6 else side_);side_=s;u=s.cross(t).normalized();R.append([bm.verts.new(p+s*x+u*y) for x,y in prof])
    m=len(prof)
    for i in range(n if closed else n-1):
        a,b=R[i],R[(i+1)%n]
        for j in range(m): bm.faces.new((a[j],a[(j+1)%m],b[(j+1)%m],b[j]))
    if not closed: bm.faces.new(R[0][::-1]);bm.faces.new(R[-1])
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);return obj(name,bm,mat)
def rect(w,h,r=.25): k=min(w,h)*r/1.;return [(-w/2+k,-h/2),(w/2-k,-h/2),(w/2,-h/2+k),(w/2,h/2-k),(w/2-k,h/2),(-w/2+k,h/2),(-w/2,h/2-k),(-w/2,-h/2+k)]
def disc(r,n=8): return [(r*math.cos(2*math.pi*i/n),r*math.sin(2*math.pi*i/n)) for i in range(n)]
def stitches(name,path,mat,step=.0045,length=.0030,r=.00045,normal=(0,0,1)):
    """Real thread: short raised capsules that dive into the leather."""
    P=np.array([tuple(p) for p in path],float);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))];bm=bmesh.new();nrm=Vector(normal)
    for s in np.arange(step*.5,d[-1]-length,step):
        a,b=(Vector([np.interp(q,d,P[:,k]) for k in range(3)]) for q in(s,s+length));t=(b-a).normalized();w=t.cross(nrm).normalized();ring=[]
        for k,(f,h) in enumerate(((0,-.4),(.25,.55),(.75,.55),(1,-.4))): c=a.lerp(b,f)+nrm*(r*h*1.6);ring.append([bm.verts.new(c+(w*math.cos(x)+nrm*math.sin(x))*r) for x in(0,math.pi*.5,math.pi,math.pi*1.5)])
        for p,q in zip(ring,ring[1:]):
            for i in range(4): bm.faces.new((p[i],p[(i+1)%4],q[(i+1)%4],q[i]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);return obj(name,bm,mat)
def material(name,color,worn,rough=.5,metal=0.,wear=.6,grain=900.,grime=.5,rough_worn=None):
    """Paint recipe: base colour, rubbed edges from curvature, grime in cavities from ambient occlusion, and a fine grain."""
    m=bpy.data.materials.new(name);m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();N=nt.nodes.new;L=nt.links.new;lin=lambda h:tuple((lambda c:c/12.92 if c<=.04045 else((c+.055)/1.055)**2.4)(int(h[i:i+2],16)/255) for i in(1,3,5))+(1,)
    g=N("ShaderNodeNewGeometry");ao=N("ShaderNodeAmbientOcclusion");ao.inputs["Distance"].default_value=.02;ao.samples=16;tc=N("ShaderNodeTexCoord");n1=N("ShaderNodeTexNoise");n1.inputs["Scale"].default_value=grain;n2=N("ShaderNodeTexNoise");n2.inputs["Scale"].default_value=38;n2.inputs["Detail"].default_value=6;[L(tc.outputs["Object"],x.inputs["Vector"]) for x in(n1,n2)]
    def math_(op,a,b): q=N("ShaderNodeMath");q.operation=op;q.use_clamp=op!="ADD";[L(v,q.inputs[i]) if hasattr(v,"links") or not isinstance(v,(int,float)) else setattr(q.inputs[i],"default_value",v) for i,v in enumerate((a,b))];return q.outputs[0]
    e=math_("MULTIPLY",math_("SUBTRACT",g.outputs["Pointiness"],.505),11.);e=math_("MULTIPLY",e,math_("ADD",math_("MULTIPLY",n2.outputs["Fac"],1.5),-.15));e=math_("MULTIPLY",e,wear*2)
    mix=N("ShaderNodeMix");mix.data_type="RGBA";mix.inputs["A"].default_value=lin(color);mix.inputs["B"].default_value=lin(worn);L(e,mix.inputs["Factor"])
    gr=N("ShaderNodeMix");gr.data_type="RGBA";gr.blend_type="MULTIPLY";gr.inputs["Factor"].default_value=1;L(mix.outputs["Result"],gr.inputs["A"]);f=math_("MULTIPLY",math_("ADD",math_("MULTIPLY",n1.outputs["Fac"],.45),.78),math_("ADD",math_("MULTIPLY",ao.outputs["AO"],grime),1-grime));cb=N("ShaderNodeCombineColor");[L(f,cb.inputs[i]) for i in range(3)];L(cb.outputs[0],gr.inputs["B"])
    em=N("ShaderNodeEmission");out=N("ShaderNodeOutputMaterial");L(gr.outputs["Result"],em.inputs["Color"]);L(em.outputs[0],out.inputs["Surface"])
    r=N("ShaderNodeMapRange");r.inputs["To Min"].default_value=rough;r.inputs["To Max"].default_value=rough_worn if rough_worn is not None else max(.12,rough-.12);L(e,r.inputs["Value"]);c2=N("ShaderNodeCombineColor");L(math_("ADD",r.outputs[0],math_("MULTIPLY",math_("ADD",n2.outputs["Fac"],-.5),.12)),c2.inputs[0]);c2.inputs[1].default_value=metal;L(ao.outputs["AO"],c2.inputs[2]);m["paint"]=gr.name;m["surface"]=c2.name;m["em"]=em.name;m.diffuse_color=lin(color);return m
def finish(name,out,size=1024,weld=1e-6):
    """Apply modifiers, join, unwrap, bake colour and surface maps, return the object. Also writes <name>_Base.png and <name>_Surface.png."""
    sc=bpy.context.scene;obs=[o for o in sc.objects if o.type=="MESH"];bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.convert(target="MESH");bpy.ops.object.join();o=bpy.context.view_layer.objects.active;o.name=name;bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=weld);bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]);seen=set();turned=0
    for f0 in bm.faces:       # every closed piece must face outwards; the game culls back faces, Blender's renders do not show the mistake
        if f0.index in seen: continue
        st=[f0];isl=[];seen.add(f0.index)
        while st:
            f=st.pop();isl.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g.index not in seen: seen.add(g.index);st.append(g)
        bmesh.ops.recalc_face_normals(bm,faces=isl);c=sum((f.calc_center_median() for f in isl),Vector())/len(isl)
        if sum((f.calc_center_median()-c).dot(f.normal)*f.calc_area() for f in isl)<0: bmesh.ops.reverse_faces(bm,faces=isl);turned+=1
    print("PIECES turned",turned);bm.to_mesh(o.data);bm.free()
    bpy.ops.object.shade_smooth();m=o.modifiers.new("WN","WEIGHTED_NORMAL");m.keep_sharp=True;o.data.set_sharp_from_angle(angle=math.radians(38));bpy.ops.object.modifier_apply(modifier="WN")
    bpy.ops.object.mode_set(mode="EDIT");bpy.ops.mesh.select_all(action="SELECT");bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.004,area_weight=.2);bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(margin=.004);bpy.ops.object.mode_set(mode="OBJECT")
    sc.render.engine="CYCLES";sc.cycles.device="CPU";sc.cycles.samples=12;sc.render.bake.margin=6;res={}
    for kind in("paint","surface"):
        im=bpy.data.images.new(f"{name}_{kind}",size,size,float_buffer=kind=="surface");im.colorspace_settings.name="sRGB" if kind=="paint" else "Non-Color"
        for mt in o.data.materials:
            nt=mt.node_tree;nt.links.new(nt.nodes[mt[kind]].outputs["Result" if kind=="paint" else 0],nt.nodes[mt["em"]].inputs["Color"]);t=nt.nodes.get("Bake") or nt.nodes.new("ShaderNodeTexImage");t.name="Bake";t.image=im;nt.nodes.active=t
        bpy.ops.object.bake(type="EMIT");res[kind]=im
    res["paint"].filepath_raw=f"{out}/Prop_{name}_Base.png";res["paint"].file_format="PNG";res["paint"].save()
    p=np.empty(size*size*4,"f4");res["surface"].pixels.foreach_get(p);p=p.reshape(-1,4);q=np.stack([p[:,1],p[:,2],p[:,1]*0,1-p[:,0]],1).clip(0,1)   # URP Lit: metallic R, occlusion G, smoothness A
    s=bpy.data.images.new(f"{name}_ms",size,size,alpha=True);s.colorspace_settings.name="Non-Color";s.pixels.foreach_set(q.astype("f4").ravel());s.filepath_raw=f"{out}/Prop_{name}_Surface.png";s.file_format="PNG";s.save();k=o.data.materials[0];o.data.materials.clear();o.data.materials.append(k);o.data.polygons.foreach_set("material_index",[0]*len(o.data.polygons));print("BAKED",name,"verts",len(o.data.vertices),"tris",sum(len(f.vertices)-2 for f in o.data.polygons),flush=True);return o
def export(o,path):
    """FBX for Unity: metres, Y up, no extra axis transforms on the root."""
    bpy.ops.object.select_all(action="DESELECT");o.select_set(True);bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={"MESH"},apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",bake_space_transform=True,mesh_smooth_type="FACE",use_mesh_modifiers=True,add_leaf_bones=False,path_mode="STRIP")
def picture(o,path,size=(900,700),wire=False,view=(1.1,-1.5,.9),dist=3.,tex=None):
    """Plain grey studio: painted render or wireframe over clay."""
    sc=bpy.context.scene;sc.render.engine="CYCLES";sc.cycles.samples=40;sc.cycles.use_denoising=True;sc.render.resolution_x,sc.render.resolution_y=size;w=bpy.data.worlds.get("W") or bpy.data.worlds.new("W");sc.world=w;w.use_nodes=True;w.node_tree.nodes["Background"].inputs[0].default_value=(.35,.36,.38,1);w.node_tree.nodes["Background"].inputs[1].default_value=.9;sc.view_settings.view_transform="Standard"
    for n in("Cam","Key"):
        if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])
    bb=[o.matrix_world@Vector(c) for c in o.bound_box];c=sum(bb,Vector())/8;R=max((b-c).length for b in bb);cam=bpy.data.cameras.new("Cam");cam.lens=85;cam.clip_start=.001;co=bpy.data.objects.new("Cam",cam);sc.collection.objects.link(co);v=Vector(view).normalized();co.location=c+v*R*dist*1.55;co.rotation_euler=(-v).to_track_quat("-Z","Y").to_euler();sc.camera=co;li=bpy.data.lights.new("Key","SUN");li.energy=3.2;li.angle=.15;lo=bpy.data.objects.new("Key",li);sc.collection.objects.link(lo);lo.rotation_euler=(.75,.25,.7)
    old=list(o.data.materials);view_=bpy.data.materials.get("View") or bpy.data.materials.new("View");view_.use_nodes=True;nt=view_.node_tree;nt.nodes.clear();b=nt.nodes.new("ShaderNodeBsdfPrincipled");t=nt.nodes.new("ShaderNodeOutputMaterial");nt.links.new(b.outputs[0],t.inputs[0])
    if wire: wn=nt.nodes.new("ShaderNodeWireframe");wn.use_pixel_size=True;wn.inputs[0].default_value=1.1;mx=nt.nodes.new("ShaderNodeMix");mx.data_type="RGBA";mx.inputs["A"].default_value=(.62,.60,.57,1);mx.inputs["B"].default_value=(.02,.05,.09,1);nt.links.new(wn.outputs[0],mx.inputs["Factor"]);nt.links.new(mx.outputs["Result"],b.inputs["Base Color"]);b.inputs["Roughness"].default_value=.8
    elif tex:
        i=nt.nodes.new("ShaderNodeTexImage");i.image=bpy.data.images.load(tex[0],check_existing=True);nt.links.new(i.outputs[0],b.inputs["Base Color"]);j=nt.nodes.new("ShaderNodeTexImage");j.image=bpy.data.images.load(tex[1],check_existing=True);j.image.colorspace_settings.name="Non-Color";sp=nt.nodes.new("ShaderNodeSeparateColor");nt.links.new(j.outputs[0],sp.inputs[0]);nt.links.new(sp.outputs[0],b.inputs["Metallic"]);iv=nt.nodes.new("ShaderNodeInvert");nt.links.new(j.outputs[1],iv.inputs["Color"]);nt.links.new(iv.outputs[0],b.inputs["Roughness"])
    idx=[p.material_index for p in o.data.polygons];o.data.materials.clear();o.data.materials.append(view_);sc.render.filepath=path;bpy.ops.render.render(write_still=True);o.data.materials.clear();[o.data.materials.append(m) for m in old];o.data.polygons.foreach_set("material_index",idx)
