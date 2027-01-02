"""Street surfaces from Poly Haven scans (CC0).   python surfaces.py <folder with the unpacked scans> [names]
Writes the same file names the district materials already use: _albedo (sRGB), _normal (OpenGL), _ms (R metal, G occlusion, A smoothness)."""
import sys,os,zlib,numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as blur
OUT=os.path.normpath(os.path.dirname(os.path.abspath(__file__))+"/../../Assets/DistrictUnit/Textures/Surfaces");N=1024;SRC="."
lin=lambda x:np.where(x<=.04045,x/12.92,((x+.055)/1.055)**2.4);srgb=lambda x:np.where(x<=.0031308,x*12.92,1.055*np.clip(x,0,None)**(1/2.4)-.055)
def im(s,f,gray=False): a=np.asarray(Image.open(f"{SRC}/{s}/{f}.jpg").convert("L" if gray else "RGB").resize((N,N),Image.LANCZOS)).astype("f4")/255;return a
def scan(s,rot=0):
    c,n,r,a=lin(im(s,"diff")),im(s,"nor")*2-1,im(s,"rough",1),im(s,"ao",1)
    if rot: c,n,r,a=(np.rot90(q) for q in(c,n,r,a));n=np.dstack([-n[...,1],n[...,0],n[...,2]])
    return dict(c=c.copy(),n=n.copy(),r=r.copy(),a=a.copy(),m=np.zeros((N,N),"f4"))
def rgb(h): return lin(np.array([int(h[i:i+2],16) for i in(1,3,5)])/255.)
def grade(s,h,k=1.,contrast=1.):
    """Move the mean colour to h, keep every stain."""
    c=s["c"];m=c.reshape(-1,3).mean(0);g=c.mean(2,keepdims=True);base=c*(1-k)+(g/g.mean()*m)*k*.6+c*k*.4;s["c"]=np.clip((base/base.reshape(-1,3).mean(0))**contrast*rgb(h),0,1);return s
def noise(name,cells,oct=4):
    g=np.random.default_rng(zlib.crc32(name.encode()));o=np.zeros((N,N));a=1
    for k in range(oct):
        q=cells*2**k;t=g.random((q,q));p=np.pad(t,2,mode="wrap");e=int(N/q*2);b=np.asarray(Image.fromarray((p*255).astype("u1")).resize((N+2*e,)*2,Image.BICUBIC)).astype("f4")/255;o+=a*b[e:e+N,e:e+N];a*=.5
    return (o-o.min())/(o.max()-o.min())
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def mix(a,b,m):
    for k in a: q=m[...,None] if a[k].ndim==3 else m;a[k]=a[k]*(1-q)+b[k]*q
    return a
def bump(s,h,k):
    """Add a height field (wrapped) to the normals."""
    dx=(np.roll(h,-1,1)-np.roll(h,1,1))*k;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*k;s["n"][...,0]-=dx;s["n"][...,1]+=dy;return s
def save(name,s,ao=.55):
    c=s["c"]*(1-ao+ao*s["a"][...,None]);c=c*.80+c.mean(2,keepdims=True)*.20;n=s["n"]/np.linalg.norm(s["n"],axis=2,keepdims=True);u=lambda a:Image.fromarray((np.clip(a,0,1)*255+.5).astype("u1"))
    u(srgb(c)).save(f"{OUT}/{name}_albedo.png",optimize=True);u(n*.5+.5).save(f"{OUT}/{name}_normal.png",optimize=True);u(np.dstack([s["m"],s["a"],s["m"]*0,1-s["r"]])).save(f"{OUT}/{name}_ms.png",optimize=True);print(name,flush=True)
def asphalt_wet():
    s=grade(scan("asphalt_02"),"#333438",.5,1.15);p=sm(.55,.70,noise("puddle",3,4));d=sm(.35,.75,noise("damp",4,4));s["c"]*=(1-.30*d-.25*p)[...,None];s["r"]=s["r"]*(1-.35*d);s["r"]=s["r"]*(1-p)+.22*p;s["n"][...,:2]*=(1-.85*p)[...,None];return s
def pavement_slab(): s=grade(scan("concrete_tiles_02"),"#77746d",.6);g=noise("grime",4,5);s["c"]*=(1-.38*sm(.45,.9,g))[...,None];s["r"]*=.92;return s
def mud_gravel(): s=mix(grade(scan("gravel_road"),"#6a5642",.3,1.25),grade(scan("road_damaged_clean"),"#4b3d2f",.2,1.2),sm(.35,.65,noise("mud",4)));p=sm(.72,.80,noise("mudpool",3));s["r"]=s["r"]*(1-p)+.10*p;s["c"]*=(1-.35*p)[...,None];s["n"][...,:2]*=(1-.8*p)[...,None];return s
def concrete_industrial(): return grade(scan("dirty_concrete"),"#85837c",.2,1.1)
def concrete_unfinished(): return grade(scan("concrete_wall_004"),"#82807a",.7,1.3)
def plaster(src,h,name,k=.5,chips=.0,under="damaged_plaster"):
    s=grade(scan(src),h,k,1.2);st=noise(name,5,5);run=blur(np.random.default_rng(zlib.crc32(name.encode())).random((N,N)),(90,2.2),mode="wrap");run=(run-run.min())/(run.max()-run.min());s["c"]*=(1-.20*sm(.5,.95,st)-.22*sm(.55,.95,run))[...,None]
    if chips: d=scan(under);e=noise(name+"chip",6,5);m=sm(1-chips,1-chips+.035,e);rim=sm(1-chips-.03,1-chips,e)*(1-m);mix(s,d,m);s["c"]*=(1-.35*rim)[...,None];bump(s,-m.astype("f4"),1.3)
    return s
def plaster_cream(): return plaster("yellow_plaster","#c9bb9a","cream",.9,.16)
def plaster_ochre(): return plaster("yellow_plaster","#b8925c","ochre",.3,.20)
def plaster_sage(): return plaster("blue_plaster_weathered","#83907b","sage",.85,.17)
def plaster_terracotta(): return plaster("red_plaster_weathered","#a5745f","terra",.45,.18)
def plaster_worn_teal():
    s=plaster("yellow_plaster","#c2b291","tealtop",.8,.12);t=plaster("blue_plaster_weathered","#3f706a","teal",.35,.22,"worn_plaster_wall");y=np.linspace(0,1,N)[:,None]+(noise("edge",16,3)-.5)*.012;m=sm(.418,.424,y)*np.ones((1,N));return mix(s,t,m)
def redbrick_raw(): return grade(scan("red_brick_03"),"#9a5f48",.15,1.05)
def stone_quay(): s=grade(scan("large_sandstone_blocks_01"),"#8b8571",.45);y=np.linspace(0,1,N)[:,None];s["c"]*=(1-.35*sm(.6,1,y+.2*(noise("tide",5)-.5)))[...,None];return s
def sheet(src,h,name,rust=.0,rot=0,metal=.35,k=.85):
    s=grade(scan(src,rot),h,k,1.1);e=noise(name,5,6);m=sm(1-rust,1-rust+.16,e) if rust else np.zeros((N,N));r=grade(scan("metal_grate_rusty"),"#7a4526",.1);r["n"]=s["n"];r["c"]=rgb("#74412a")*(.45+.9*noise(name+"r",24,4))[...,None];r["r"]=r["r"]*0+.88;mix(s,r,m*.92);s["m"]=metal*(1-m);drip=blur(m,(26,1.5),mode="wrap");s["c"]*=1-drip[...,None]*np.array([.18,.34,.42])*(1-m[...,None]);return s
def corrugated_steel(): return sheet("corrugated_iron_02","#84898a","csteel",.36,0,.55)
def corrugated_roof_soft(): return sheet("worn_corrugated_iron","#8d8b87","croof",.42,0,.45,.3)
def shutter_rust(): return sheet("rusty_metal_shutter","#82453a","shr",.28,0,.25,.9)
def shutter_teal(): return sheet("rusty_metal_shutter","#4c7a7c","sht",.25,0,.25,.95)
def painted(top,bottom=None,split=.58):
    s=scan("rusty_painted_metal");c=s["c"];paint=sm(.05,.16,c[...,0]-c[...,2]);l=c.mean(2)/c.mean(2)[paint>.5].mean();col=np.ones((N,N,3))*rgb(top)
    if bottom: y=np.linspace(0,1,N)[:,None,None];col=np.where(y>split,rgb(bottom),col)
    s["c"]=np.clip(c*(1-paint[...,None])+col*l[...,None]*paint[...,None],0,1);s["m"]=paint*.25;return s
def container_rust():
    s=painted("#3c5f7c");x=np.arange(N)/N*16%1;h=(sm(.08,.22,x)*(1-sm(.58,.72,x)))[None]*np.ones((N,1));bump(s,h.astype("f4"),1.6);s["a"]*=.72+.28*h;return s
def ferry_hull():
    s=painted("#2b4c55","#7c342b");u=np.arange(N)/N;h=sum(np.exp(-((u-p)/.0022)**2) for p in(.25,.5,.75));bump(s,(h[None]*np.ones((N,1))).astype("f4"),.9);bump(s,(sum(np.exp(-((u-p)/.0022)**2) for p in(.3,.58,.85))[:,None]*np.ones((1,N))).astype("f4"),.9);return s
def checker(n,a,b,name,rough,grout="#5b564d"):
    s=grade(scan("dirty_concrete"),"#b0aca2",.5,.75);y,x=np.mgrid[0:N,0:N]/N*n;i,j=x.astype(int),y.astype(int);g=np.random.default_rng(zlib.crc32(name.encode()));v=g.uniform(.84,1.08,(n,n))[j,i];tone=s["c"]/s["c"].reshape(-1,3).mean(0);speck=(noise(name+"s",90,2)-.5)*.22+1
    col=np.where(((i+j)%2==0)[...,None],rgb(a),rgb(b));d=np.minimum(np.minimum(x%1,1-x%1),np.minimum(y%1,1-y%1));e=sm(.010,.024,d);s["c"]=np.clip((col*tone**.8*(v*speck)[...,None])*e[...,None]+rgb(grout)*(1-e[...,None])*tone,0,1);w=noise(name+"w",4);s["r"]=(rough+.35*w)*e+.9*(1-e);s["n"][...,:2]*=.25;return bump(s,e.astype("f4"),.8)
def market_terrazzo(): return checker(6,"#b9a98a","#96745c","terr",.22)
def tile_shopfloor(): return checker(8,"#b3a994","#3c4346","shop",.18)
def wood(h,name,gap): s=grade(scan("wood_planks_grey",1),h,.8,1.1);s["c"]*=(1-gap*sm(.5,.9,noise(name,5,4)))[...,None];return s
def wood_crates(): return wood("#8a6845","crate",.35)
def wood_slat_crate():
    s=wood("#9a7850","slat",.3);y=np.arange(N)/N*6%1;e=(sm(.03,.07,y)*(1-sm(.90,.94,y)))[:,None]*np.ones((1,N));s["c"]*=(.10+.90*e)[...,None];return bump(s,e.astype("f4"),2)
def catwalk_grate(): s=grade(scan("metal_grate_rusty"),"#56524c",.75,1.2);s["m"][:]=.55;s["r"]*=.8;return s
def curb_egypt():
    s=grade(scan("concrete_wall_008"),"#8b867a",.4,1.2);x=np.arange(N)/N*2%1;e=noise("curb",7,5);stripe=(x<.5)[None]*np.ones((N,1));wear=1-sm(.60,.70,e);tone=s["c"]/s["c"].reshape(-1,3).mean(0);col=np.where(stripe[...,None]>.5,rgb("#b98f2c"),rgb("#26272a"));s["c"]=np.clip(s["c"]*(1-wear[...,None]*.9)+col*tone*wear[...,None]*.9,0,1);y=np.linspace(0,1,N)[:,None];s["c"]*=(1-.45*sm(.7,1,y+.15*(e-.5)))[...,None];return s
def train_livery():
    s=painted("#39424c");y=np.linspace(0,1,N)[:,None]*np.ones((1,N));b=scan("rusty_painted_metal");p=sm(.05,.16,b["c"][...,0]-b["c"][...,2]);l=b["c"].mean(2)/b["c"].mean(2)[p>.5].mean();l=.75+.25*l
    for a,z,h in((.215,.655,"#c9982a"),(.655,.73,"#96302a")): m=((y>=a)&(y<z))*p;s["c"]=s["c"]*(1-m[...,None])+np.clip(rgb(h)*l[...,None],0,1)*m[...,None]
    u=np.arange(N)/N;return bump(s,(sum(np.exp(-((u-q/6)/.002)**2) for q in range(1,6))[None]*np.ones((N,1))).astype("f4"),.8)
ALL=[asphalt_wet,pavement_slab,mud_gravel,concrete_industrial,concrete_unfinished,plaster_cream,plaster_ochre,plaster_sage,plaster_terracotta,plaster_worn_teal,redbrick_raw,stone_quay,corrugated_steel,corrugated_roof_soft,shutter_rust,shutter_teal,container_rust,ferry_hull,market_terrazzo,tile_shopfloor,wood_crates,wood_slat_crate,catwalk_grate,curb_egypt,train_livery]
if __name__=="__main__":
    SRC=sys.argv[1];w=sys.argv[2:]
    for f in ALL:
        if not w or f.__name__ in w: save(f.__name__,f())
