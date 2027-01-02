"""Seam-safe reduction for people.py.   blender -b -P slim.py -- in.npz out.npz
Blender's collapse keeps texture seams and open edges closed; names are V<i>, F<i> (quads), U<i> (corner uv), T<i> target triangles."""
import sys,bpy,bmesh,numpy as np
a,b=sys.argv[sys.argv.index("--")+1:];d=np.load(a);o={}
for i in range(sum(k[0]=="V" for k in d.files)):
    V,F,U,t=d[f"V{i}"],d[f"F{i}"],d[f"U{i}"],int(d[f"T{i}"]);m=bpy.data.meshes.new("m");f=[tuple(q) if len(set(q))==4 else tuple(dict.fromkeys(q)) for q in F.tolist()];m.from_pydata(V.tolist(),[],f);l=m.uv_layers.new(name="u");co=[]
    for q,u in zip(F.tolist(),U):
        s=[];
        for x,y in zip(q,u):
            if x not in s: s.append(x);co+=[y[0],y[1]]
    l.data.foreach_set("uv",np.array(co,"f4"));ob=bpy.data.objects.new("o",m);bpy.context.scene.collection.objects.link(ob);bpy.context.view_layer.objects.active=ob;n=sum(len(p.vertices)-2 for p in m.polygons)
    if n>t: k=ob.modifiers.new("D","DECIMATE");k.ratio=t/n;k.use_collapse_triangulate=True
    T_=ob.modifiers.new("T","TRIANGULATE");e=ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh();v=np.empty(len(e.vertices)*3,"f4");e.vertices.foreach_get("co",v);p=np.empty(len(e.polygons)*3,"i4");e.polygons.foreach_get("vertices",p);u=np.empty(len(e.loops)*2,"f4");e.uv_layers[0].data.foreach_get("uv",u);o[f"V{i}"]=v.reshape(-1,3);o[f"F{i}"]=p.reshape(-1,3);o[f"U{i}"]=u.reshape(-1,3,2)
np.savez(b,**o)
