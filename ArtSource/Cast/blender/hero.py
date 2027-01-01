"""One finished character as an editable Blender scene: tailored body, scanned head, armature, weights and three poses.
   blender -b -P blender/hero.py -- Gomaa     ->  blender/Hero_Gomaa.blend and check pictures
Frame 1 bind, 10 standing, 20 seated, 30 arms raised. Use it to inspect, sculpt or weight paint; permanent changes belong in tailor.py, where `seat()` is the worked example."""
import bpy,sys,os,struct,math,numpy as np;HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE];from kit import *
ROOT=os.path.normpath(HERE+"/../../..");PIC=os.environ.get("CAST_PICTURES",HERE+"/pictures");S=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))      # Unity <-> Blender, its own inverse
def body(name):
    d=open(f"{ROOT}/Assets/CastUnit/Data/Bodies/{name}.wsbd.bytes","rb").read();ver,nv,ni,nb=struct.unpack_from("<4i",d,4);o=20;B=[]
    for _ in range(nb): l=d[o];n=d[o+1:o+1+l].decode();o+=1+l;p=np.frombuffer(d,"<f4",3,o);R=np.frombuffer(d,"<f4",9,o+12).reshape(3,3);o+=48;B.append((n,p,R))
    scale,hb=struct.unpack_from("<2f",d,o);o+=8;rest=np.frombuffer(d,"<f4",nb*3,o).reshape(-1,3);o+=nb*12;k=12+(3 if ver>1 else 0);a=np.frombuffer(d,"<f4",nv*k,o).reshape(nv,k);o+=nv*k*4;ix=np.frombuffer(d,"<u1",nv*4,o).reshape(-1,4);o+=nv*4;w=np.frombuffer(d,"<f4",nv*4,o).reshape(-1,4);o+=nv*16;t=np.frombuffer(d,"<i4",ni,o).reshape(-1,3);return B,rest,scale,hb,a,ix,w,t
def head(name):
    d=open(f"{ROOT}/Assets/CastUnit/Data/Heads/{name}.wshd.bytes","rb").read();_,vc,ic,bs,uv=struct.unpack_from("<5i",d,4);a=np.frombuffer(d,"<f4",vc*12,72).reshape(vc,12);t=np.frombuffer(d,"<i4",ic,72+vc*48).reshape(-1,3);r=open(f"{ROOT}/Assets/CastUnit/Data/HeadRepairs/{name}.whrp.bytes","rb").read();b=(len(t)+7)//8;drop=np.unpackbits(np.frombuffer(r,"u1",b,12),bitorder="little")[:len(t)].astype(bool);off=np.frombuffer(r,"<i2",vc*3,12+b).reshape(-1,3)*1e-5;col=np.frombuffer(r,"<u2",vc*3,12+b+vc*6).reshape(-1,3)/4096;return a[:,:3]+off,t[~drop],col,a[:,10:12],uv
def add(name,v,t,col,mat):
    m=bpy.data.meshes.new(name);m.from_pydata(v[:,[0,2,1]].tolist(),[],t[:,::-1].tolist());c=m.color_attributes.new("Paint","FLOAT_COLOR","POINT");c.data.foreach_set("color",np.hstack([col,np.ones((len(col),1))]).astype("f4").ravel());m.materials.append(mat);m.polygons.foreach_set("use_smooth",[True]*len(m.polygons));m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return o
def paint(image=None):
    m=bpy.data.materials.new("Paint");m.use_nodes=True;nt=m.node_tree;b=nt.nodes["Principled BSDF"];a=nt.nodes.new("ShaderNodeVertexColor");a.layer_name="Paint";b.inputs["Roughness"].default_value=.75;out=a.outputs[0]
    if image: i=nt.nodes.new("ShaderNodeTexImage");i.image=bpy.data.images.load(image);x=nt.nodes.new("ShaderNodeMix");x.data_type="RGBA";x.blend_type="MULTIPLY";x.inputs["Factor"].default_value=1;nt.links.new(i.outputs[0],x.inputs["A"]);nt.links.new(out,x.inputs["B"]);out=x.outputs["Result"]
    nt.links.new(out,b.inputs["Base Color"]);return m
def main(name):
    reset();B,rest,sc,hb,a,ix,w,t=body(name);names=[b[0] for b in B];I={n:i for i,n in enumerate(names)};arm=bpy.data.armatures.new("Rig");ao=bpy.data.objects.new("Rig",arm);bpy.context.collection.objects.link(ao);bpy.context.view_layer.objects.active=ao;bpy.ops.object.mode_set(mode="EDIT");bind={}
    P={"Spine":"Hips","Chest":"Spine","Neck":"Chest","Head":"Neck"}
    for s in "LR":
        P.update({"Clavicle"+s:"Chest","UpperArm"+s:"Clavicle"+s,"Forearm"+s:"UpperArm"+s,"Hand"+s:"Forearm"+s,"ForearmTwist"+s:"Forearm"+s,"Thigh"+s:"Hips","Shin"+s:"Thigh"+s,"Foot"+s:"Shin"+s,"Toe"+s:"Foot"+s})
        for f,c in(("Thumb",("Thumb2","Thumb3")),("Index",("Index2","Index3")),("Middle",("Middle2","Middle3")),("RingPinky",("Ring2","Ring3")),("Pinky",("Pinky2","Pinky3"))): P[f+s]="Hand"+s;P[c[0]+s]=f+s;P[c[1]+s]=c[0]+s
    eb={}
    for n,p,R in B:
        M=np.eye(4);M[:3,:3]=R;M[:3,3]=p;bind[n]=S@Matrix(M.tolist())@S;e=arm.edit_bones.new(n);h=Vector((p[0],p[2],p[1]));d=Vector((-R[0,1],-R[2,1],-R[1,1]));L=.05 if any(k in n for k in("Thumb","Index","Middle","Ring","Pinky","Toe","Clavicle","Twist")) else .10;e.head=h;e.tail=h+(Vector((0,0,1)) if n in("Hips","Spine","Chest","Neck","Head") else d)*L;eb[n]=e
    for n,p in P.items(): eb[n].parent=eb[p]
    bpy.ops.object.mode_set(mode="OBJECT");o=add(name,a[:,:3],t,a[:,6:9],paint())
    for n in names: o.vertex_groups.new(name=n)
    for k in range(4):
        for b in np.unique(ix[:,k]):
            m=np.where((ix[:,k]==b)&(w[:,k]>0))[0]
            for v in np.unique(np.round(w[m,k],3)): o.vertex_groups[names[b]].add(m[np.round(w[m,k],3)==v].tolist(),float(v),"ADD")
    hv,ht,hc,uv,has=head(name);hp=rest[I["Head"]]-[0,0,hb];hm=paint(f"{ROOT}/Assets/CastUnit/Textures/Face_{name}.png" if has else None);h=add(name+"_Head",hv+hp,ht,hc,hm)
    if has: l=h.data.uv_layers.new(name="UV");li=np.empty(len(h.data.loops),int);h.data.loops.foreach_get("vertex_index",li);l.data.foreach_set("uv",uv[li].astype("f4").ravel())
    h.vertex_groups.new(name="Head").add(list(range(len(hv))),1,"REPLACE")
    for q in(o,h): m=q.modifiers.new("Rig","ARMATURE");m.object=ao;q.parent=ao
    # forward kinematics in game space, same conventions as CastSkeleton
    def E(x,y,z): x,y,z=(math.radians(q) for q in(x,y,z));return Matrix.Rotation(y,4,"Y")@Matrix.Rotation(x,4,"X")@Matrix.Rotation(z,4,"Z")
    R0={n:Vector(rest[i]) for n,i in I.items()}
    def pose(frame,rot,hips=None):
        W={}
        for n in names:
            if n.endswith(("2L","3L","2R","3R")) or n[:-1] in("Thumb","Index","Middle","RingPinky","Pinky"): continue
            base=n[:-1]=="ForearmTwist";loc=(R0["Hand"+n[-1]]-R0["Forearm"+n[-1]])*.5 if base else R0[n]-(R0[P[n]] if n in P else Vector());loc=Vector(hips) if n=="Hips" and hips else loc;W[n]=(W[P[n]] if n in P else Matrix())@Matrix.Translation(loc)@rot.get(n,Matrix())
        for s in "LR":
            H=W["Hand"+s]@bind_u["Hand"+s].inverted()
            for n in names:
                if n[-1]==s and n not in W: W[n]=H@bind_u[n]
        for n in names:
            pb=ao.pose.bones[n];D=S@(W[n]@bind_u[n].inverted())@S;pb.matrix=D@pb.bone.matrix_local;bpy.context.view_layer.update();pb.rotation_mode="QUATERNION";[pb.keyframe_insert(c,frame=frame) for c in("location","rotation_quaternion")]
    bind_u={n:S@m@S for n,m in bind.items()}
    for pb in ao.pose.bones: pb.rotation_mode="QUATERNION";[pb.keyframe_insert(c,frame=1) for c in("location","rotation_quaternion")]
    arms=lambda u,f,z:{k:v for s,d in(("L",-1),("R",1)) for k,v in(("UpperArm"+s,E(u,0,d*z)),("Forearm"+s,E(f,0,0)))}
    pose(10,arms(-4,-14,7));pose(20,{**arms(-22,-58,8),"Hips":E(-4,0,0),"Spine":E(-3,0,0),"ThighL":E(-80,-8,-3),"ThighR":E(-80,8,3),"ShinL":E(84,0,0),"ShinR":E(84,0,0),"FootL":E(4,0,0),"FootR":E(4,0,0)},(0,.592*sc,0));pose(30,{**arms(0,-8,165),"ClavicleL":E(0,0,-14),"ClavicleR":E(0,0,14)})
    sce=bpy.context.scene;sce.frame_end=30;seat=box("Seat",(.5,.5,.44),paint(),(0,-.05,.20),b=.02);seat.hide_render=True;bpy.ops.wm.save_as_mainfile(filepath=f"{HERE}/Hero_{name}.blend",compress=True)
    # measured facts: how deep does the seated body sink into the seat, how far does skin stretch?
    dg=bpy.context.evaluated_depsgraph_get();rep=[]
    for fr in(1,10,20,30):
        sce.frame_set(fr);e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()).data;v=np.empty(len(e.vertices)*3);e.vertices.foreach_get("co",v);v=v.reshape(-1,3);ed=t[:,[0,1]];l=np.linalg.norm(v[ed[:,0]]-v[ed[:,1]],axis=1);l0=np.linalg.norm(a[ed[:,0],:3]-a[ed[:,1],:3],axis=1);m=l0>.004;rep.append(f"frame {fr}: height {v[:,2].min():.3f}..{v[:,2].max():.3f} m, back at hip {v[(abs(v[:,2]-(.95 if fr!=20 else .59)*sc)<.05)&(abs(v[:,0])<.2)][:,1].min():.3f} m, edge stretch p99 {np.quantile(l[m]/l0[m],.99):.2f}")
    print("\n".join("POSE "+r for r in rep),flush=True)
    sce.render.engine="CYCLES";sce.cycles.samples=24;sce.cycles.use_denoising=True;sce.render.resolution_x,sce.render.resolution_y=420,760;w_=bpy.data.worlds.new("W");sce.world=w_;w_.use_nodes=True;w_.node_tree.nodes["Background"].inputs[0].default_value=(.45,.46,.48,1);sce.view_settings.view_transform="Standard";li=bpy.data.lights.new("Key","SUN");li.energy=2.2;li.angle=.2;lo=bpy.data.objects.new("Key",li);sce.collection.objects.link(lo);cam=bpy.data.cameras.new("Cam");cam.lens=85;co=bpy.data.objects.new("Cam",cam);sce.collection.objects.link(co);sce.camera=co;clay=bpy.data.materials.new("Wire");clay.use_nodes=True;nt=clay.node_tree;wn=nt.nodes.new("ShaderNodeWireframe");wn.use_pixel_size=True;wn.inputs[0].default_value=.55;mx=nt.nodes.new("ShaderNodeMix");mx.data_type="RGBA";mx.inputs["A"].default_value=(.66,.63,.6,1);mx.inputs["B"].default_value=(.03,.06,.1,1);nt.links.new(wn.outputs[0],mx.inputs["Factor"]);nt.links.new(mx.outputs["Result"],nt.nodes["Principled BSDF"].inputs["Base Color"])
    shots=[(10,0,0,0),(10,90,0,0),(10,180,0,0),(20,60,0,1),(30,0,0,0),(10,135,1,0),(20,110,1,1)]
    for i,(fr,yaw,wire,st) in enumerate(shots):
        sce.frame_set(fr);seat.hide_render=not st;c=Vector((0,0,.93*sc if not st else .72));c.z+=.14 if fr==30 else 0;y=math.radians(yaw);v=Vector((math.sin(y),math.cos(y),.06)).normalized();co.location=c+v*(7.4 if fr==30 else 6.2);co.rotation_euler=(-v).to_track_quat("-Z","Y").to_euler();lo.rotation_euler=(v+Vector((.5,.2,.9))).to_track_quat("Z","Y").to_euler();bpy.context.view_layer.material_override=clay if wire else None;sce.render.filepath=f"{PIC}/hero_{i}.png";bpy.ops.render.render(write_still=True)
    print("HERO",name,len(a),"verts",len(names),"bones",flush=True)
main(sys.argv[sys.argv.index("--")+1] if "--" in sys.argv else "Gomaa")
