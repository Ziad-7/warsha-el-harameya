"""Hangs every garment with Blender's cloth solver.
   1. python build_cast.py --export <dir>      writes the cut garments and the bodies under them
   2. blender -b -P blender/drape.py -- <dir> [name ...]
   3. python build_cast.py                      sews collars, pockets and buttons onto the hung cloth and writes the game data
Results are small offset files in blender/drape, so step 1 and 2 are only needed after a cut or a body changes."""
import bpy,sys,os,glob,time,numpy as np
HERE=os.path.dirname(os.path.abspath(__file__));OUT=os.path.join(HERE,"drape")
#            mass  tension bending damping excess  (excess: how much longer the cloth is than the shell it was cut on)
FABRIC={0:(.22,16,.6,6,.022),1:(.42,32,2.2,8,.020),2:(.55,40,5.,10,.015),3:(.32,12,1.6,8,.016),4:(.15,18,.45,5,.026),9:(.18,20,.35,5,.016)}
def swap(a): return np.asarray(a,float)[:,[0,2,1]]          # Unity (y up, left handed) <-> Blender (z up, right handed)
def mesh(name,v,f):
    m=bpy.data.meshes.new(name);m.from_pydata(swap(v).tolist(),[],[list(dict.fromkeys(q))[::-1] for q in f.tolist()]);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return o
def run(path,frames=26,keep=False):
    t=time.time();z=np.load(path);nm=os.path.basename(path)[:-4];bpy.ops.wm.read_factory_settings(use_empty=True);sc=bpy.context.scene
    h,f,pin=z["h"],z["f"],z["pin"];fab=int(z["fabric"]);mass,ten,bend,damp,ex=FABRIC.get(fab,FABRIC[0])
    # The collider is the surface the cut was made on, a little inside, so cloth and skin never fight over the same millimetre.
    c=mesh("Body",z["under"]-z["bn"]*.0015,f);c.modifiers.new("Collision","COLLISION");c.collision.thickness_outer=.002;c.collision.thickness_inner=.02;c.collision.cloth_friction=9
    g=mesh("Garment",h,f);vg=g.vertex_groups.new(name="pin");low=h[:,1]<h[:,1].min()+.012
    from collections import defaultdict
    w=np.where(pin,1.,0.);w[low&pin]=.55 if nm.endswith("_top") else 1.
    if nm.endswith("_top"):     # shoulder seams and placket carry the chest panel, so it stays one plane instead of swagging under each pectoral
        s_=float(z["scale"]);u=np.clip((h[:,1]/s_-1.10)/.10,0,1)*np.clip((.17-abs(h[:,0])/s_)/.04,0,1);w=np.maximum(w,np.where(~pin,u*(.34 if (h[:,2]>0).any() else 0)*(h[:,2]>0)+u*.16*(h[:,2]<=0),0))
    for i in np.where(w>0)[0]: vg.add([int(i)],float(w[i]),"REPLACE")
    m=g.modifiers.new("Cloth","CLOTH");s=m.settings;s.quality=7;s.mass=mass;s.tension_stiffness=s.compression_stiffness=ten;s.shear_stiffness=ten*.4;s.bending_stiffness=bend;s.tension_damping=s.compression_damping=damp;s.bending_damping=.5;s.air_damping=2;s.vertex_group_mass="pin";s.pin_stiffness=1;s.shrink_min=-ex
    k=m.collision_settings;k.distance_min=.002;k.collision_quality=3;k.use_self_collision=False
    sc.frame_start=1;sc.frame_end=frames;m.point_cache.frame_start=1;m.point_cache.frame_end=frames
    for i in range(1,frames+1): sc.frame_set(i)
    e=g.evaluated_get(bpy.context.evaluated_depsgraph_get());r=np.empty(len(h)*3);e.data.vertices.foreach_get("co",r);r=swap(r.reshape(-1,3));d=r-h
    bad=~np.isfinite(d).all(1);d[bad]=0;l=np.linalg.norm(d,axis=1);nd=(d*z["bn"]).sum(1);print("  raw mean xyz mm",(d.mean(0)*1e3).round(1),"along normal p5/50/95",np.percentile(nd*1e3,[5,50,95]).round(1),"pinned",np.linalg.norm(d[pin],axis=1).mean()*1e3);lim=.030;d*=np.minimum(1,lim/np.maximum(l,1e-9))[:,None];d[pin&~low]=0
    # Never under the skin side of the shell.
    dep=((h+d-z["under"])*z["bn"]).sum(1);low_=np.clip((h[:,1].min()+.16-h[:,1])/.10,0,1) if nm.endswith("_top") else 0;floor=.0008+low_*.5*z["ease"];d+=z["bn"]*np.maximum(floor-dep,0)[:,None]*(~pin|low)[:,None]
    np.savez_compressed(f"{OUT}/{nm}.npz",d=np.round(d*1e4).astype("<i2"),key=z["key"]);print("DRAPED",nm,len(h),"moved mm mean %.1f max %.1f"%(l.mean()*1e3,l.max()*1e3),"clamped",int((l>lim).sum()),"%.0fs"%(time.time()-t),flush=True)
    if keep: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE,nm+"_drape.blend"),compress=True)
a=sys.argv[sys.argv.index("--")+1:];keep="--keep" in a;a=[x for x in a if x!="--keep"];os.makedirs(OUT,exist_ok=True)
for p in sorted(glob.glob(a[0]+"/*.npz")):
    if len(a)==1 or any(os.path.basename(p).startswith(n) for n in a[1:]): run(p,keep=keep)
