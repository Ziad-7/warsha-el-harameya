"""One command: python build_cast.py  ->  Assets/CastUnit/Data/Bodies/*.wsbd.bytes  (read by CastPrefabBuilder in Unity)."""
import os,struct,sys,json,hashlib,numpy as np
import heads as H,fit as F,wardrobe as Wd,tailor as T
from civilians import CIV
OUT=f"{H.ROOT}/Assets/CastUnit/Data/Bodies"
def occlusion(V,N,F3,n=40):
    """Ambient occlusion from depth maps; grounds collars, pockets, hems and sleeves."""
    import moderngl,bake
    c=bake.ctx();R=512;fb=c.framebuffer([c.renderbuffer((R,R),components=1,dtype="f4")],c.depth_renderbuffer((R,R)));pr=c.program(vertex_shader="#version 330\nin vec3 p;uniform mat3 m;uniform vec3 o;out float d;void main(){vec3 q=m*(p-o);d=q.z;gl_Position=vec4(q.xy,q.z*.5,1);}",fragment_shader="#version 330\nin float d;out float f;void main(){f=d;}")
    o=(V.max(0)+V.min(0))/2;sc=1/(np.linalg.norm(V.max(0)-V.min(0))/2*1.01);va=c.vertex_array(pr,[(c.buffer(V.astype("f4").tobytes()),"3f","p")],c.buffer(F3.astype("i4").tobytes()));pr["o"].value=tuple(o);acc=np.zeros(len(V));w=np.zeros(len(V));g=(1+5**.5)/2
    for i in range(n):
        y=1-2*(i+.5)/n;r=(1-y*y)**.5;a=2*np.pi*i/g;d=np.array([r*np.cos(a),y*.9+.1,r*np.sin(a)]);d/=np.linalg.norm(d);u=np.cross(d,[0,1,0.01]);u/=np.linalg.norm(u);v=np.cross(d,u);M=np.stack([u,v,-d])*sc
        fb.use();c.enable(moderngl.DEPTH_TEST);fb.clear(9.,depth=1.);pr["m"].write(M.T.astype("f4").tobytes());va.render();D=np.frombuffer(fb.read(components=1,dtype="f4"),"f4").reshape(R,R)
        q=(V+N*.004-o)@M.T;ix=np.clip(((q[:,0]*.5+.5)*R).astype(int),0,R-1);iy=np.clip(((q[:,1]*.5+.5)*R).astype(int),0,R-1);vis=q[:,2]<=D[iy,ix]+.006*sc*1.4;k=np.maximum(N@d,0);acc+=vis*k;w+=k
    fb.release();return acc/np.maximum(w,1e-6)
def assemble(B,drop=()):
    V=[];Fq=[];C=[];W=[];M=[];K=[];ends=[];n=0
    for p in B.parts:
        if p["name"] in drop: continue
        outer=p.get("outer",len(p["f"]));f,(v,w,c,r,k,cu),_=T.compact(p["f"],p["V"],p["W"],p["col"],p["rough"],np.broadcast_to(np.asarray(p["fab"],float),(len(p["V"]),)),p["V"] if p.get("cut") is None else p["cut"]);K.append(cu);ends.append((n,n+len(v),p["name"]));V.append(v);W.append(w);C.append(np.clip(c,0,1));M.append(np.stack([k,r],1))
        for q in(f[:outer],f[outer:]):
            if len(q): Fq.append(F.quads2tris(q+n))
        n+=len(v)
    V,W,C,M,K=map(np.vstack,(V,W,C,M,K));ok=lambda t:t[np.linalg.norm(np.cross(V[t[:,1]]-V[t[:,0]],V[t[:,2]]-V[t[:,0]]),axis=1)>1e-10];Fq=[ok(t) for t in Fq];F3=np.vstack(Fq)
    N=np.zeros_like(V);a=np.cross(V[F3[:,1]]-V[F3[:,0]],V[F3[:,2]]-V[F3[:,0]])
    for i in range(3): np.add.at(N,F3[:,i],a)
    N/=np.maximum(np.linalg.norm(N,axis=1,keepdims=True),1e-12);N[np.linalg.norm(N,axis=1)<.5]=[0,1,0]
    for a,z,nm in ends:      # locks shade as one head of hair, not as separate blades
        if nm=="hair": hp=B.r["hp"];c=np.stack([np.zeros(z-a),np.minimum(V[a:z,1],hp[1]+.07),np.full(z-a,hp[2]-.02)],1);o=V[a:z]-c;o/=np.maximum(np.linalg.norm(o,axis=1,keepdims=True),1e-9);m=N[a:z]*.55+o*.75;N[a:z]=m/np.maximum(np.linalg.norm(m,axis=1,keepdims=True),1e-9)
    if not(np.isfinite(V).all() and np.isfinite(W).all()): raise SystemExit("non-finite data")
    return V,N,C,M,W,F3,Fq,K
def write(name,B,drop=(),target=0):
    V,N,C,M,W,F3,Fq,K=assemble(B,drop);ao=occlusion(V,N,F3)
    if target:
        import simplify
        area=[np.linalg.norm(np.cross(V[t[:,1]]-V[t[:,0]],V[t[:,2]]-V[t[:,0]]),axis=1).sum() for t in Fq];w=[a**.6*len(t)**.4 for a,t in zip(area,Fq)];out=[];base=0;sel=[]
        for t,k in zip(Fq,w):
            u,inv=np.unique(t,return_inverse=True);g,i=simplify.pick(V[u],inv.reshape(t.shape),max(24,int(target*k/sum(w))));out.append(g+base);sel.append(u[i]);base+=len(i)
        F3=np.vstack(out);i=np.concatenate(sel);V,N,C,M,W,ao,K=(a[i] for a in(V,N,C,M,W,ao,K))
    sk=M[:,0]==T.SKIN;ao=np.where(sk,.5+.5*ao,ao)      # occlusion was taken with curled fingers; open hands must not keep those shadows
    C=C*(.42+.58*np.clip(ao*1.15,0,1))[:,None]
    i=np.argsort(-W,1)[:,:4];w=np.take_along_axis(W,i,1);w/=np.maximum(w.sum(1,keepdims=True),1e-9)
    o=bytearray(b"WSBD")+struct.pack("<4i",2,len(V),F3.size,len(F.BONES))
    for b in F.BONES:
        R,p,_=B.G[b];rb=b.encode();o+=struct.pack("<B",len(rb))+rb+np.asarray(p,"<f4").tobytes()+np.asarray(R,"<f4").tobytes()
    rest=F.rig_rest(B.s,B.spec.get("sw",1),B.spec.get("heel",0.));o+=struct.pack("<2f",B.s,B.hb)
    for b in F.BONES:   # rest offset from the parent for the joints the rig places itself
        o+=np.asarray(rest.get(b,[0,0,0]),"<f4").tobytes()
    a=np.hstack([V,N,C,ao[:,None],M,K]).astype("<f4");o+=a.tobytes()+i.astype("<u1").tobytes()+w.astype("<f4").tobytes()+F3.astype("<i4").tobytes()
    os.makedirs(OUT,exist_ok=True);open(f"{OUT}/{name}.wsbd.bytes","wb").write(o);print(name,"verts",len(V),"tris",len(F3),"KB",len(o)//1024,hashlib.sha1(o).hexdigest()[:10])
def below(name,B):
    """What a player sees looking down at himself: no arms, no neck, nothing above the breastbone."""
    keep=[]
    for p in B.parts:
        if p["name"] in("hands","neck","collar","cuff","lace","farhead"): continue
        a=sum(p["W"][:,F.IX[b+S]] for b in("UpperArm","Forearm","ForearmTwist","Hand","Clavicle") for S in "LR");ok=(a<.30)&(p["V"][:,1]<1.33*B.s);q=dict(p);f=p["f"];q["f"]=f[ok[f].all(1)];q.pop("outer",None)
        if len(q["f"]): keep.append(q)
    sv=B.parts;B.parts=keep;write(name+"_Below",B,target=15000);B.parts=sv
def arms(name,sp,sides):
    """Close-up arms for the first-person view and the captor insert: same tailoring, smoother hands."""
    sp=dict(sp);B=Wd.dress(name,1,sp);ok=[F.IX[b+S] for S in sides for b in("UpperArm","Forearm","ForearmTwist","Hand","Thumb","Thumb2","Thumb3","Index","Index2","Index3","Middle","Middle2","Middle3","RingPinky","Ring2","Ring3","Pinky","Pinky2","Pinky3")];P=[]
    for p in B.parts:
        if p["name"] not in("top","cuff","hands"): continue
        V,f,W,c,r=p["V"],p["f"],p["W"],p["col"],p["rough"]
        if p["name"]=="hands": X,f=T.subdivide(np.hstack([V,W,c,r[:,None]]),f);k=V.shape[1]+W.shape[1];V,W,c,r=X[:,:3],X[:,3:k],X[:,k:k+3],X[:,k+3]
        keep=np.zeros(len(V),bool)
        for S in sides: a,b=B.G["UpperArm"+S][1],B.G["Forearm"+S][1];keep|=((V-a)@(b-a)/((b-a)@(b-a))>.12)&(W[:,ok].sum(1)>.55)&(V[:,0]*(-1 if S=="L" else 1)>0)
        f=f[keep[f].all(1)];p=dict(p);p.pop("outer",None);W=W.copy()
        for S in sides:
            m=V[:,0]*(-1 if S=="L" else 1)>0;rest=1-W[:,ok].sum(1);W[m,F.IX["UpperArm"+S]]+=rest[m]
        z=np.ones(W.shape[1],bool);z[ok]=False;W[:,z]=0;P.append(dict(p,V=V,f=f,W=W,col=c,rough=r,cut=None))
    if os.environ.get('CAST_EXPORT'): return
    B.parts=P;write("Captor_Arm" if name=="Captor" else name+"_Arms",B,target=0 if name in("Ziad","Captor") else 19000)
def one(n):
    import women
    if n in women.WOMEN or n in women.STREET: return women.export(n)
    if n=="Arms": return arms("Ziad",Wd.CAST["Ziad"],"LR")
    if n.endswith("_Sleeves"):      # everyone else's first-person hands, cut on Ziad's rig so all sockets and grips stay valid
        z=Wd.CAST["Ziad"];o=n[:-8];sp=dict(Wd.CAST[o],s=z["s"],sw=z["sw"],id=o+"Fp");sp["mix"]=dict(sp["mix"]);sp["mix"].update({"l-hand-scale-incr":.15,"r-hand-scale-incr":.15});return arms(o,sp,"LR")
    if n=="Captor":
        sp=dict(CIV["MicrobusDriver"],id="Captor");sp["top"]=dict(sp["top"],color="#1c1b1d",worn="#3a3634",wear=.5,fabric=Wd.LEATHER,rough=.48,sleeve=1.93,slack=.03,crease=.007);sp["under"]=sp["buttons"]=sp["pockets"]=None;return arms("Captor",sp,"R")
    if n in Wd.CAST:
        B=Wd.dress(n,1);write(n,B);write(n+"_Peer",B,drop=("lace",),target=14000);below(n,B);import look,women,simplify;hv,ht,hc,hn=look.headpart(n,B.r["head"],B.r["hp"]);women.far(n,B,hv,ht,hc)
    else:
        import crowd;crowd.build(n,lambda a,b:write(a,b,target=9000))
if __name__=="__main__":
    if sys.argv[1:2]==["--export"]:   # cut garments for blender/drape.py
        os.makedirs(sys.argv[2],exist_ok=True);os.environ["CAST_EXPORT"]=os.path.abspath(sys.argv[2])
        import women;women_=list(women.WOMEN)+list(women.STREET)
        for n in sys.argv[3:] or list(Wd.CAST)+list(CIV)+["Captor"]+women_+[n+"_Sleeves" for n in Wd.CAST if n!="Ziad"]:
            if n in Wd.CAST: Wd.dress(n,1)
            elif n=="Captor" or n.endswith("_Sleeves"): one(n)
            elif n in women_: women.dress_her(n,1 if n in women.WOMEN else 0,cut=True)
            else:
                import crowd;crowd.build(n,None,cut=True)
        sys.exit()
    import women;a=sys.argv[1:] or list(Wd.CAST)+list(CIV)+["Arms","Captor"]+list(women.WOMEN)+list(women.STREET)+[n+"_Sleeves" for n in Wd.CAST if n!="Ziad"]
    if len(a)==1: one(a[0])
    else:
        import subprocess;q=list(a);run=[];bad=0
        while q or run:
            while q and len(run)<6: run.append(subprocess.Popen([sys.executable,__file__,q.pop(0)]))
            run[0].wait();bad|=run.pop(0).returncode
        sys.exit(bad)
