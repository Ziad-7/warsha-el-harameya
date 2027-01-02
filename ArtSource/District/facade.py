"""Flat facades for buildings nobody can reach: the modelled windows of street.py photographed straight on, one pass per map.
blender -b -P facade.py -- <scan folder> [facade_apartment_a facade_apartment_b facade_factory_glass]"""
import sys,os,math,random;HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE]
import street as ST;from street import *
DST=os.path.normpath(HERE+"/../../Assets/DistrictUnit/Textures/Surfaces");A=sys.argv[sys.argv.index("--")+1:];SRC=A[0];S=12.
def image(nt,f,non=False): t=nt.nodes.new("ShaderNodeTexImage");t.image=bpy.data.images.load(f);t.image.colorspace_settings.name="Non-Color" if non else "sRGB";return t
def wall_mat(tex):
    m=bpy.data.materials.new("Wall");m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();e=nt.nodes.new("ShaderNodeEmission");o=nt.nodes.new("ShaderNodeOutputMaterial");nt.links.new(e.outputs[0],o.inputs[0]);a=image(nt,f"{DST}/{tex}_albedo.png");s=image(nt,f"{DST}/{tex}_ms.png",True);ao=nt.nodes.new("ShaderNodeAmbientOcclusion");ao.inputs["Distance"].default_value=.5;mx=nt.nodes.new("ShaderNodeMixRGB");mx.blend_type="MULTIPLY";mx.inputs[0].default_value=.85;nt.links.new(a.outputs[0],mx.inputs[1]);nt.links.new(ao.outputs["AO"],mx.inputs[2]);m["w"]=(mx.name,s.name,e.name);return m
def shoot(name):
    sc=bpy.context.scene;sc.render.engine="CYCLES";sc.cycles.samples=12;sc.cycles.use_denoising=False;sc.render.resolution_x=sc.render.resolution_y=1024;sc.view_settings.view_transform="Standard";sc.render.film_transparent=False;w=bpy.data.worlds.new("W");sc.world=w;w.use_nodes=True;w.node_tree.nodes["Background"].inputs[0].default_value=(0,0,0,1)
    c=bpy.data.cameras.new("C");c.type="ORTHO";c.ortho_scale=S;co=bpy.data.objects.new("C",c);sc.collection.objects.link(co);co.location=(0,30,S/2);co.rotation_euler=(math.pi/2,0,math.pi);sc.camera=co;c.clip_end=60;glow=[o for o in bpy.data.objects if o.name.startswith("Glow")];out={}
    nm=bpy.data.materials.new("N");nm.use_nodes=True;nt=nm.node_tree;nt.nodes.clear();g=nt.nodes.new("ShaderNodeNewGeometry");ma=nt.nodes.new("ShaderNodeVectorMath");ma.operation="MULTIPLY_ADD";ma.inputs[1].default_value=(-.5,.5,.5);ma.inputs[2].default_value=(.5,.5,.5);se=nt.nodes.new("ShaderNodeSeparateXYZ");co_=nt.nodes.new("ShaderNodeCombineXYZ");e=nt.nodes.new("ShaderNodeEmission");o=nt.nodes.new("ShaderNodeOutputMaterial");nt.links.new(g.outputs["Normal"],ma.inputs[0]);nt.links.new(ma.outputs[0],se.inputs[0]);nt.links.new(se.outputs[0],co_.inputs[0]);nt.links.new(se.outputs[2],co_.inputs[1]);nt.links.new(se.outputs[1],co_.inputs[2]);nt.links.new(co_.outputs[0],e.inputs[0]);nt.links.new(e.outputs[0],o.inputs[0])
    for k in("albedo","surface","normal","emission"):
        raw=k in("surface","normal");sc.view_settings.view_transform="Raw" if raw else "Standard"
        for o_ in glow: o_.hide_render=k!="emission"
        for m in bpy.data.materials:
            nt=m.node_tree
            if "em" in m: e=nt.nodes[m["em"]];src=nt.nodes[m["paint" if k=="albedo" else "surface"]];e.inputs["Strength"].default_value=0 if k=="emission" else 1;nt.links.new(src.outputs["Result" if k=="albedo" else 0],e.inputs["Color"])
            if "w" in m: a,s,e=m["w"];e=nt.nodes[e];e.inputs["Strength"].default_value=0 if k=="emission" else 1;nt.links.new(nt.nodes[a if k=="albedo" else s].outputs[0],e.inputs["Color"])
        sc.view_layers[0].material_override=nm if k=="normal" else None;f=f"{PIC}/{name}_{k}.png";sc.render.image_settings.file_format="PNG";sc.render.image_settings.color_mode="RGB";sc.render.filepath=f;bpy.ops.render.render(write_still=True);im=bpy.data.images.load(f);im.colorspace_settings.name="Non-Color";p=np.empty(1024*1024*4,"f4");im.pixels.foreach_get(p);out[k]=p.reshape(1024,1024,4)
    def put(n,a): im=bpy.data.images.new(n,1024,1024,alpha=a.shape[2]==4);im.colorspace_settings.name="Non-Color";q=np.ones((1024,1024,4),"f4");q[...,:a.shape[2]]=a;im.pixels.foreach_set(q.ravel());im.filepath_raw=f"{DST}/{name}_{n}.png";im.file_format="PNG";im.save()
    # kit surfaces hold (roughness, metal, occlusion); the wall picture already is (metal, occlusion, 0)
    s=out["surface"];wall=s[...,2]<.02;rough=np.where(wall,.86,s[...,0]);put("albedo",out["albedo"][...,:3]);put("normal",out["normal"][...,:3]);put("ms",np.dstack([np.where(wall,0,s[...,1]),np.ones_like(rough),rough*0,1-rough]));put("emission",out["emission"][...,:3]);print("FACADE",name,flush=True)
def glow(x,z,w,h,r):
    m=bpy.data.materials.new("Lit");m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();e=nt.nodes.new("ShaderNodeEmission");o=nt.nodes.new("ShaderNodeOutputMaterial");nt.links.new(e.outputs[0],o.inputs[0]);tc=nt.nodes.new("ShaderNodeTexCoord");wv=nt.nodes.new("ShaderNodeTexWave");wv.inputs["Scale"].default_value=5;wv.inputs["Distortion"].default_value=2;nt.links.new(tc.outputs["Object"],wv.inputs[0]);rp=nt.nodes.new("ShaderNodeValToRGB");k=r.uniform(.7,1);rp.color_ramp.elements[0].color=(.34*k,.17*k,.055*k,1);rp.color_ramp.elements[1].color=(.78*k,.47*k,.19*k,1);nt.links.new(wv.outputs[0],rp.inputs[0]);nt.links.new(rp.outputs[0],e.inputs[0])
    o=box("Glow",(w,.004,h),m,(x,-.152,z+h/2),(0,0,0),0);o["nm"]="g"
def move(fn,x,z):
    b=set(bpy.data.objects);fn();
    for o in set(bpy.data.objects)-b: o.matrix_world=Matrix.Translation((x,0,z))@o.matrix_world
def face(tex,holes):
    """Wall with openings, tiling every 12 m because nothing crosses the border."""
    m=wall_mat(tex);xs=sorted({-S/2,S/2}|{x+s*w/2 for x,z,w,h in holes for s in(-1,1)});zs=sorted({0,S}|{q for x,z,w,h in holes for q in(z,z+h)});bm=bmesh.new();uv=bm.loops.layers.uv.new()
    for a,b in zip(xs,xs[1:]):
        for c,d in zip(zs,zs[1:]):
            if any(abs((a+b)/2-x)<w/2 and z<(c+d)/2<z+h for x,z,w,h in holes): continue
            f=bm.faces.new([bm.verts.new(p) for p in((b,0,c),(a,0,c),(a,0,d),(b,0,d))]);[setattr(l[uv],"uv",((-l.vert.co.x+S/2)/4,l.vert.co.z/4)) for l in f.loops]
    for x,z,w,h in holes:
        for P in(((x-w/2,0,z),(x-w/2,-.17,z),(x-w/2,-.17,z+h),(x-w/2,0,z+h)),((x+w/2,-.17,z),(x+w/2,0,z),(x+w/2,0,z+h),(x+w/2,-.17,z+h))): f=bm.faces.new([bm.verts.new(p) for p in P]);[setattr(l[uv],"uv",(l.vert.co.y/4,l.vert.co.z/4)) for l in f.loops]
    o=obj("Wall",bm,m);o["nm"]="w"
def apartment(tex,seed):
    r=random.Random(seed);M=mats("Building");H=[]
    for j in range(4):
        for i in range(4):
            x=-4.5+3*i;z=3*j+.75;k=r.random();lit=r.random()<.27
            if (i+j*3+seed)%5==0: H.append((x,z-.55,1.30,2.25));move(lambda:balcony_door(M),x,z-.55);move(lambda:(bx((2.5,.8,.13),M["conc"],(0,.4,-.06)),[bx((.02,.02,.90),M["iron"],(-1.22+.1355*q,.78,.45),b=0) for q in range(19)],bx((2.5,.05,.04),M["iron"],(0,.78,.90))),x,z-.55);lit and glow(x,z+.10,1.18,1.50,r)
            else:
                t="A" if k<.42 else "B" if k<.66 else "C";w,h=(1.40,1.20) if t=="C" else (1.10,1.35);H.append((x,z,w,h));move(lambda:window(w,h,M,t),x,z);lit and t!="B" and glow(x,z,w-.1,h-.1,r)
                if r.random()<.22: ac=box("ac",(.80,.34,.54),M["white"],(x+1.12 if t!="A" else x,.2,z-.62 if t=="A" else z+.2),(0,0,0),.02,2);ac["nm"]="a";move(lambda:cy(.2,.02,M["dark"],(0,.375,0),(math.pi/2,0,0),20),x+(1.0 if t!="A" else -.12),z+(-.62 if t=="A" else .2))
    for j in range(4): bx((S,.10,.13),M["conc"],(0,.03,3*j+.03),b=.01)
    for x in(-2.95,3.02): bx((.10,.10,S),M["steel"],(x,.07,S/2),b=0);[bx((.14,.14,.09),M["steel"],(x,.07,1.5+3*j),b=0) for j in range(4)]
    face(tex,H)
def factory():
    r=random.Random(3);M=mats("Building");H=[]
    for j in range(2):
        for i in range(3):
            x=-4+4*i;z=.9+6*j;w,h=3.1,4.2;H.append((x,z,w,h));n,k=6,7
            def frame():
                for a in range(n+1): bx((.045,.06,h),M["iron"],(-w/2+w*a/n,-.12,h/2),b=0)
                for b in range(k+1): bx((w,.06,.045),M["iron"],(0,-.12,h*b/k),b=0)
                for a in range(n):
                    for b in range(k): q=r.random();bx((w/n-.03,.006,h/k-.03),M["dark"] if q<.10 else M["glass"] if q<.72 else M["steel"] if q<.80 else M["white"],(-w/2+w*(a+.5)/n,-.13,h*(b+.5)/k),b=0)
                bx((w+.3,.24,.12),M["conc"],(0,.05,-.06),b=.01)
            move(frame,x,z)
            for a in range(n):
                for b in range(k):
                    if r.random()<.30: glow(x-w/2+w*(a+.5)/n,z+h*b/k+.02,w/n-.05,h/k-.05,r)
    face("redbrick_raw",H)
if __name__=="__main__":
    for n in A[1:] or ("facade_apartment_a","facade_apartment_b","facade_factory_glass"):
        ST.LOW=False;reset();ST.cur[0]="x";{"facade_apartment_a":lambda:apartment("plaster_ochre",1),"facade_apartment_b":lambda:apartment("plaster_cream",2),"facade_factory_glass":factory}[n]()
        for o in [o for o in bpy.data.objects if o.type=="MESH"]: apply(o)
        shoot(n)
