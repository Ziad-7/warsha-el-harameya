"""Small repairs on top of the seven scans. The scan files are never rewritten: this stores which triangles to leave out, how far to tuck the
ragged rim into the throat, and a colour correction. Faces, proportions and expression shapes stay as scanned.
   python repair.py   ->  Assets/CastUnit/Data/HeadRepairs/*.whrp.bytes"""
import numpy as np,os,struct,heads as H
from scipy.spatial import cKDTree
OUT=f"{H.ROOT}/Assets/CastUnit/Data/HeadRepairs";TEX=f"{H.ROOT}/Assets/CastUnit/Textures"
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def line(h,p): return p[:,1]-(h["chin"]+.016-np.clip(p[:,2]-.075,-.125,.05)*.62)
CUT={"Ziad":-.020,"Seif":-.036,"Gomaa":-.046,"Hesham":-.034,"Essmat":-.036,"Fathallah":-.028,"Wageeh":-.022}
BEARD={"Ziad","Wageeh","Fathallah"}
def noise(p,f,seed):
    r=np.random.RandomState(seed);o=np.zeros(len(p))
    for _ in range(7): k=r.normal(size=3);k*=f*(.6+.8*r.rand())/np.linalg.norm(k);o+=np.sin(p@k+r.rand()*6.28)
    return o/3.5
def paint(n,h,p,c):
    """Colour rules shared by painted vertices and texels. p: head space, c: linear colour."""
    e=h["eye"];x=abs(p[:,0]);skin=np.array(h["skin"],float);ref=np.median(c[(x<.05)&(x>.02)&(abs(p[:,1]-e[1]+.03)<.012)&(p[:,2]>e[2]-.04)],0);L=lambda q:q@np.array([.3,.6,.1]);c=c.copy();lum=L(c)/max(L(ref),1e-3)
    u=np.unique(h["t"]);v=h["v"];lobe=v[(abs(v[:,0])>.9*np.abs(v[u][abs(v[u][:,1]-e[1]+.02)<.03][:,0]).max())&(abs(v[:,1]-e[1]+.02)<.035)];ez=np.median(lobe[:,2])
    if n not in("Ziad","Wageeh","Fathallah","Essmat"):   # hair colour that bled onto the jaw and neck below the ears
        m=(p[:,1]<e[1]-.045)&(p[:,2]<e[2]-.045)&(p[:,2]>ez-.030)&(lum<.55);good=(p[:,1]<e[1]-.02)&(p[:,2]<e[2]-.02)&(lum>.70)&(lum<1.25)
        if m.any() and good.any(): _,j=cKDTree(p[good]).query(p[m],min(24,int(good.sum())));c[m]=np.median(c[good][j],1)
    if n not in("Ziad",):  # a faded sideburn instead of a block of hair that ends in a blur
        zf=p[:,2]-ez+.005*noise(p,140,9);end=e[1]-.036*st(.072,.040,zf)+.006*noise(p,160,3);w=st(.050,.062,x)*st(.026,.034,zf)*st(.084,.060,zf)*st(end-.012,end+.030,p[:,1])*st(e[1]+.055,e[1]+.035,p[:,1]);w=np.clip(w*(.80+.25*noise(p,420,5)),0,.88)
        hair=np.minimum(np.array(h["hair"])*1.5+.006,.05);c+=(hair-c)*(w*(L(c)>L(hair)[...,None].max()))[:,None]
    return c
def build(n):
    h=H.load(n);v,t=h["v"],h["t"];l=line(h,v);back=v[:,2]<-.030;cut=CUT[n];low=(l<cut)&~back
    drop=low[t].all(1)
    e=np.stack([np.linalg.norm(v[t[:,i]]-v[t[:,(i+1)%3]],axis=1) for i in range(3)],1);drop|=(v[t][:,:,1].mean(1)<h["eye"][1]-.083)&(v[t][:,:,2].mean(1)<-.050)&(n=="Seif");drop|=(e.max(1)>.016)&(v[t][:,:,1].max(1)<h["eye"][1]-.045)&(v[t][:,:,2].mean(1)<-.02)   # loose strands at the nape
    off=np.zeros_like(v);keep=np.unique(t[~drop]);edge=low&np.isin(np.arange(len(v)),keep);off[edge,1]+=(cut-l[edge])*.9     # the cut edge becomes one clean line
    w=st(cut+.016,cut,l)*st(-.036,-.020,v[:,2]);off-=h["n"]*(.0075*w)[:,None]                          # and sinks into the throat instead of ending above it
    col=h["c"][:,:3].astype(float)
    if h["hasuv"]:      # a photograph times the vertex colour: correct the product through the vertex colour
        from PIL import Image
        im=np.asarray(Image.open(f"{TEX}/Face_{n}.png").convert("RGB"))/255.;a=h["uv"];px=im[np.clip(((1-a[:,1])*im.shape[0]).astype(int),0,im.shape[0]-1),np.clip((a[:,0]*im.shape[1]).astype(int),0,im.shape[1]-1)]**2.2;mix=px*col;new=paint(n,h,v,mix);ch=np.abs(new-mix).max(1)>1e-4;col[ch]=new[ch]/np.maximum(px[ch],.02)
    else: col=paint(n,h,v,col)
    if n in BEARD:       # beard runs under the chin to the cut, without a strip of bare skin
        lo=(l<cut+.022)&(v[:,2]>.03);ref=(l>cut+.022)&(l<cut+.045)&(v[:,2]>.04)
        if ref.any() and lo.any(): _,j=cKDTree(v[ref]).query(v[lo],40);k=col[ref][j];q=np.argsort(k@[.3,.6,.1],1)[:,6:16];tgt=np.take_along_axis(k,q[...,None],1).mean(1);col[lo]+=(tgt-col[lo])*st(cut+.022,cut+.010,l[lo])[:,None]
    o=bytearray(b"WHRP")+struct.pack("<2i",len(v),len(t))+np.packbits(drop,bitorder="little").tobytes()+np.round(off*1e5).astype("<i2").tobytes()+np.clip(col*4096+.5,0,65535).astype("<u2").tobytes()
    os.makedirs(OUT,exist_ok=True);open(f"{OUT}/{n}.whrp.bytes","wb").write(o);print(n,"dropped",int(drop.sum()),"KB",len(o)//1024)
def apply(h,n):
    p=f"{OUT}/{n}.whrp.bytes"
    if not os.path.exists(p): return h
    d=open(p,"rb").read();nv,nt=struct.unpack_from("<2i",d,4);b=(nt+7)//8;o=12;drop=np.unpackbits(np.frombuffer(d,"u1",b,o),bitorder="little")[:nt].astype(bool);o+=b;off=np.frombuffer(d,"<i2",nv*3,o).reshape(-1,3)*1e-5;o+=nv*6;col=np.frombuffer(d,"<u2",nv*3,o).reshape(-1,3)/4096.
    h=dict(h);h["v"]=h["v"]+off;h["c"]=np.hstack([col,h["c"][:,3:]]);h["t"]=h["t"][~drop];return h
if __name__=="__main__":
    for n in H.NAMES: build(n)
