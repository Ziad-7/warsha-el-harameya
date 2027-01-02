"""Everyone in El Marsa from one source: the CC0 MakeHuman body this project already uses, now with its photographed skins, modelled hair and
fitted garments (MakeHuman system assets and the CC0 packs shirts01, skirts01, suits01, glasses01, hats01). The seven scans stay untouched.
   python people.py textures <assets>         -> Textures/People_Colour.jpg, People_Normal.jpg, People_Hair.png (grids, imported as texture arrays)
   python people.py <assets> [names]          -> Data/Bodies/*.wsbd.bytes (v3), Data/Crowd and Data/People/*.wshd.bytes (v4)
Every vertex carries u, v and a layer; cloth and hair pictures are grey, the colour sits in the vertices, so one shirt can be anybody's."""
import sys,os,glob,struct,subprocess,numpy as np
import mhbase as mh,fit as F,heads as H,wardrobe as Wd,women_faces as Wf,build_cast as Cb,tailor as T_
from tailor import *
from PIL import Image
from scipy.ndimage import gaussian_filter as gblur
from scipy.spatial import cKDTree
A=os.environ.get("MH_ASSETS","");S=1024;GRID=7;TEX=f"{H.ROOT}/Assets/CastUnit/Textures"
CLOTH={"shirtjeans":("sys","male_casualsuit01"),"longtee":("sys","male_casualsuit02"),"stripes":("sys","male_casualsuit03"),"jacket":("sys","male_casualsuit05"),"tee":("sys","male_casualsuit04"),"suit":("sys","male_elegantsuit01"),"overalls":("sys","male_worksuit01"),
 "sweater":("x_shirts01","toigo_fisherman_sweater"),"polo":("x_shirts01","namuhekam_male_polo_shirt"),"blouse":("sys","female_elegantsuit01"),"ftee":("sys","female_casualsuit01"),"fsuit":("x_suits01","toigo_female_suit"),"fullskirt":("x_skirts01","toigo_long_full_skirt")}
LAYER={k:i+1 for i,k in enumerate(CLOTH)}                                        # 1..13 garments
SHOES={"brogue":("shoes01",14,0),"black":("shoes04",14,1),"plain":("shoes03",14,2),"white":("shoes05",14,3),"blue":("shoes06",15,0),"grey":("shoes02",15,1),"cap":("x:hats01/jujube_newsboy_cap",15,2),"glasses":("x:glasses01/spamrakuen_tbm_glasses_frames_01",15,3)}
MISC=16;SKINS=["m_y","m_m","m_o","f_y","f_m","f_o"];BODYSKIN={k:17+i for i,k in enumerate(SKINS)};FACE0=23
STYLES=["short01","short02","short03","short04","afro01","bob01","long01","ponytail01","braid01","bob02"];HL={k:64+i for i,k in enumerate(STYLES)};BROW=74
def find(pack,name): return f"{A}/{pack}/clothes/{name}/{name}"
def asset(kind,name):
    """Path without extension of a proxy, wherever its pack keeps it."""
    if kind=="cloth": return find(*CLOTH[name])
    if kind=="shoe":
        n=SHOES[name][0]
        if n.startswith("x:"): p,q=n[2:].split("/");return find("x_"+p,q)
        return find("sys",n)
    return {"hair":f"{A}/sys/hair/{name}/{name}","brow":f"{A}/sys/eyebrows/{name}/{name}","lash":f"{A}/sys/eyelashes/{name}/{name}","eyes":f"{A}/sys/eyes/high-poly/high-poly","teeth":f"{A}/sys/teeth/teeth_base/teeth_base","tongue":f"{A}/sys/tongue/tongue01/tongue01"}[kind]
# ---------------------------------------------------------------- proxies
class Proxy:
    """A MakeHuman proxy: each vertex hangs on three body vertices plus a scaled offset."""
    def __init__(s,path):
        mc=glob.glob(os.path.dirname(path)+"/*.mhclo");mc=path+".mhclo" if os.path.exists(path+".mhclo") else mc[0];s.scale={};s.gone=set();idx=[];w=[];off=[];mode=None;objf=None
        for l in open(mc,encoding="utf8",errors="ignore"):
            q=l.split()
            if not q or l[0]=="#": continue
            if q[0]=="verts": mode="v";continue
            if q[0]=="delete_verts": mode="d";continue
            if q[0]=="weights": mode=None
            if q[0] in("x_scale","y_scale","z_scale"): s.scale[q[0][0]]=(int(q[1]),int(q[2]),float(q[3]));continue
            if q[0]=="obj_file": objf=q[1];continue
            if mode=="v":
                try: v=[float(x) for x in q]
                except ValueError: continue
                if len(v)==1: idx.append([int(v[0])]*3);w.append([1,0,0]);off.append([0,0,0])
                elif len(v)>=9: idx.append([int(x) for x in v[:3]]);w.append(v[3:6]);off.append(v[6:9])
                elif len(v)>=6: idx.append([int(x) for x in v[:3]]);w.append(v[3:6]);off.append([0,0,0])
            elif mode=="d":
                k=0
                while k<len(q):
                    if k+2<len(q) and q[k+1]=="-": s.gone.update(range(int(q[k]),int(q[k+2])+1));k+=3
                    else:
                        if q[k].isdigit(): s.gone.add(int(q[k]))
                        k+=1
        s.idx=np.array(idx);s.w=np.array(w);s.off=np.array(off);vt=[];f=[];ft=[]
        for l in open(os.path.join(os.path.dirname(mc),objf),encoding="utf8",errors="ignore"):
            q=l.split()
            if not q: continue
            if q[0]=="vt": vt.append([float(x) for x in q[1:3]])
            elif q[0]=="f":
                a=[x.split("/") for x in q[1:5]];i=[int(x[0])-1 for x in a];t=[int(x[1])-1 if len(x)>1 and x[1] else 0 for x in a]
                if len(i)==3: i.append(i[2]);t.append(t[2])
                f.append(i);ft.append(t)
        f=np.array(f)[:,::-1];ft=np.array(ft)[:,::-1];t3=f[:,0]==f[:,1];f[t3]=np.roll(f[t3],-1,1);ft[t3]=np.roll(ft[t3],-1,1)
        key=np.stack([f.ravel(),ft.ravel()],1);u,inv=np.unique(key,axis=0,return_inverse=True);s.src=u[:,0];s.uv=np.array(vt)[u[:,1]];s.f=inv.reshape(f.shape);s.rawf=f
    def place(s,v):
        """v: morphed body in MakeHuman space (dm)."""
        k=np.array([abs(v[a][j]-v[b][j])/d for j,(a,b,d) in enumerate(s.scale.get(c,(0,0,0)) if c in s.scale else (0,1,0) for c in "xyz") if d] ) if len(s.scale)==3 else np.ones(3)
        return (v[s.idx]*s.w[:,:,None]).sum(1)+s.off*k
    def carry(s,a):
        """Any per-vertex body quantity (weights, expression deltas) at the proxy vertices."""
        w=np.clip(s.w,0,1);w=w/np.maximum(w.sum(1,keepdims=True),1e-9);return (a[s.idx]*w.reshape(w.shape+(1,)*(a.ndim-1))).sum(1)
    def parts(s):
        """Connected pieces by raw vertex, so a seam in the texture does not split a garment."""
        import scipy.sparse as sp,scipy.sparse.csgraph as cg
        n=s.rawf.max()+1;e=np.vstack([s.rawf[:,[0,1]],s.rawf[:,[1,2]],s.rawf[:,[2,3]]]);return cg.connected_components(sp.coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(max(n,len(s.idx)),)*2))[1][s.src]
# ---------------------------------------------------------------- who is who
JEANS="#56708f";DARKJ="#34435a"
def M(skin="m_y",tone="#b98a66",hair="short04",hc="#17110d",brow="eyebrow001",mou=0.,stub=.25,**k): return dict(sex="m",skinmap=skin,tone=tone,hair=hair,hc=hc,brow=brow,mou=mou,stub=stub,**k)
def W_(skin="f_y",tone="#c39a78",hair="bob01",hc="#1d130e",brow="eyebrow006",**k): return dict(sex="f",skinmap=skin,tone=tone,hair=hair,hc=hc,brow=brow,mou=0,stub=0,**k)
# wear: garment, {region: colour}, cloth kind, roughness
WHO={
"MillWorker":M("m_m","#b07f5b","short01",mou=1,stub=.5,wear=[("shirtjeans",dict(top="#5f7488",legs="#4a5058"),COTTON,.9)],shoes=("black","#5a4a3c")),
"MarketVendor":M("m_m","#a87550","short04",mou=1,stub=.7,wear=[("polo",dict(top="#b9b09a"),COTTON,.92),("longtee",dict(legs="#4b4238"),COTTON,.9)],shoes=("brogue","#b08a68"),over=dict(legs=1)),
"Commuter":M("m_y","#bd8f6b","short02",stub=.3,wear=[("suit",dict(top="#5d5a52",legs="#55524b",inner="#d8d6cd"),COTTON,.88)],shoes=("black","#ffffff")),
"MicrobusDriver":M("m_m","#a67653","short01",mou=1,stub=.6,wear=[("stripes",dict(top="#8a4a3c",legs="#454a55"),COTTON,.9)],shoes=("plain","#ffffff")),
"DockLoader":M("m_y","#8f6142","short01",stub=.8,wear=[("overalls",dict(top="#c9c2b2",legs="#5b6d84"),COTTON,.92)],shoes=("brogue","#8a6f55")),
"ElderResident":M("m_o","#b08561","short02","#86827a",brow="eyebrow008",mou=1,stub=.5,wear=[("sweater",dict(top="#8c775c"),KNIT,.95),("longtee",dict(legs="#4d453b"),COTTON,.9)],shoes=("brogue","#7c6650"),over=dict(legs=1),glasses="#3a2c22"),
"StudentM":M("m_y","#b9855f","short04","#1c130e",stub=.15,wear=[("longtee",dict(top="#7c5a3e",legs=JEANS),COTTON,.92)],shoes=("white","#e8e4da")),
"Baker":M("m_m","#a57450","short04",mou=1,stub=.5,wear=[("tee",dict(top="#dcd7ca",legs="#a8a294"),COTTON,.95)],shoes=("plain","#ffffff"),cap="#aaa69b"),
"Fisherman":M("m_o","#8a5c3d","short01","#4b453e",mou=1,stub=1.,wear=[("sweater",dict(top="#3f566c"),KNIT,.97),("longtee",dict(legs="#57503f"),COTTON,.95)],shoes=("black","#6b6250"),over=dict(legs=1),cap="#3c4149"),
"Student":W_("f_y","#c79a76","ponytail01","#2a1a12",wear=[("ftee",dict(top="#94505c",legs=JEANS),COTTON,.92)],shoes=("white","#f0ebe0"),lips="#a5625a",liner=.3),
"Shopper":W_("f_m","#c19370",None,scarf="Shopper",wear=[("blouse",dict(top="#6f8277"),COTTON,.93),("fullskirt",dict(legs="#4a4e55"),COTTON,.95)],shoes=("plain","#ffffff"),lips="#995a50",over=dict(top=1)),
"Nurse":W_("f_y","#a0704c","braid01","#14100d",wear=[("blouse",dict(top="#d5d9d5",legs="#8795a3"),COTTON,.9)],shoes=("white","#f2f0ea"),lips="#8c4b42",liner=.3),
"Clerk":W_("f_m","#b5835d","long01","#25170f",wear=[("fsuit",dict(top="#8d6b48",legs="#4f4137",inner="#d9cfba"),COTTON,.86)],shoes=("plain","#ffffff"),lips="#a84f43",liner=.5),
"Grandmother":W_("f_o","#b88b66",None,scarf="Grandmother",brow="eyebrow009",wear=[("blouse",dict(top="#34323a"),COTTON,.95),("fullskirt",dict(legs="#2f2e35"),COTTON,.95)],shoes=("plain","#ffffff"),lips="#8f5f52",over=dict(top=1)),
"Guard":M("m_m","#ab7b58",None,mou=1,stub=.3,wear=[("shirtjeans",dict(top="#3a4d66",legs="#2c3a4e"),COTTON,.86)],shoes=("black","#ffffff"),beret="#1b2634",badge=1),
"Dispatcher":W_("f_m","#caa07c","long01","#1d120d",wear=[("fsuit",dict(top="#2c6270",legs="#333a44",inner="#dccfb5"),COTTON,.84)],shoes=("plain","#ffffff"),lips="#a3433f",liner=.8,jewel=("studs",),glasses="#2a1c16"),
"Mechanic":W_("f_y","#b07f58","braid01","#14100d",wear=[("overalls",dict(top="#c7c1b4",legs="#4d6a88"),DENIM,.9)],shoes=("brogue","#8a6c50"),lips="#9b594f",liner=.2,grease=1,watch="steel"),
"Reporter":W_("f_y","#d3a984","long01","#3a2012",wear=[("jacket",dict(top="#7c3030",inner="#d2c6ae",legs=DARKJ),LEATHER,.5)],shoes=("brogue","#6a4532"),lips="#96373b",liner=.7,jewel=("hoops_s",),bag=1),
"Vendor":W_("f_m","#aa7650",None,scarf="Vendor",wear=[("blouse",dict(top="#6d5a8a"),COTTON,.93),("fullskirt",dict(legs="#5c4a78"),COTTON,.95)],shoes=("brogue","#a07a5a"),lips="#925048",liner=.6,over=dict(top=1),jewel=("bangles",)),
"Driver":W_("f_y","#98694a","braid01","#17100c",wear=[("jacket",dict(top="#6d8bad",inner="#d8d3c6",legs="#333843"),DENIM,.86)],shoes=("blue","#d8605a"),lips="#86463f",liner=.5,jewel=("hoops_l",)),
"Resident":W_("f_y","#cda079","braid01","#1a0f0b",wear=[("blouse",dict(top="#176b5d"),COTTON,.66),("fullskirt",dict(legs="#14685a"),COTTON,.66)],over=dict(top=1),shoes=("plain","#c79a50"),lips="#ab2c33",liner=1.,jewel=("drops","bracelet")),
# The seven: same clothes story as before, heads from the scans
"Ziad":dict(wear=[("jacket",dict(top="#7c2e29",inner="#3a3b42",legs=JEANS),LEATHER,.50)],shoes=("brogue","#a07a5c"),bodyskin="m_y"),
"Seif":dict(wear=[("jacket",dict(top="#b29a72",inner="#4b5a4b",legs="#3c3d41"),COTTON,.88)],shoes=("white","#dcd7cb"),bodyskin="m_y"),
"Gomaa":dict(wear=[("shirtjeans",dict(top="#5f86a8",legs="#39414d"),COTTON,.9)],shoes=("brogue","#6a5646"),bodyskin="m_m"),
"Hesham":dict(wear=[("stripes",dict(top="#8f9291",legs="#4a4a4c"),COTTON,.92)],shoes=("black","#8a847c"),bodyskin="m_y"),
"Essmat":dict(wear=[("longtee",dict(top="#4a4e55",legs="#3c5070"),KNIT,.95)],shoes=("grey","#a8a8ac"),bodyskin="m_y"),
"Fathallah":dict(wear=[("polo",dict(top="#2c7379"),COTTON,.85),("longtee",dict(legs="#363a42"),COTTON,.9)],shoes=("white","#b8bac0"),bodyskin="m_m",over=dict(legs=1)),
"Wageeh":dict(wear=[("sweater",dict(top="#bfb298"),KNIT,.94),("suit",dict(legs="#5a4b3e"),COTTON,.88)],shoes=("brogue","#8d6a50"),bodyskin="m_m",over=dict(legs=1),glasses="#2c241e"),
}
CROWD=[n for n in WHO if n in Wd.__dict__.get("CIV",{}) or n in("MillWorker","MarketVendor","Commuter","MicrobusDriver","DockLoader","ElderResident","StudentM","Baker","Fisherman","Student","Shopper","Nurse","Clerk","Grandmother","Guard")]
STORY=["Dispatcher","Mechanic","Reporter","Vendor","Driver","Resident"];FACES=[n for n in CROWD if n!="Guard"]+["Guard0","Guard1","Guard2"]+STORY;FACE={n:FACE0+i for i,n in enumerate(FACES)}
def spec_of(n):
    """Build, height and face come from the existing character sheets."""
    from civilians import CIV
    import crowd,women
    if n in Wd.CAST: return dict(Wd.CAST[n])
    if n.startswith("Guard"): sp=dict(CIV["Guard"]);fm=crowd.FACE[n if n!="Guard" else "Guard0"][0];return dict(s=sp["s"],sw=sp["sw"],mix={**sp["mix"],**male(fm)},head="-",woman=1)
    if n in CIV: sp=CIV[n];return dict(s=sp["s"],sw=1.,mix={**sp["mix"],**male(crowd.FACE[n][0])},head="-",woman=1)
    w,fc=women.STREET[n] if n in women.STREET else (women.WOMEN[n],Wf.WHO[n]);return dict(s=w["s"],sw=w["sw"],mix={**fc["mix"],**w["mix"]},head="-",woman=1,src=n)
def male(m): m=dict(m);m.setdefault("caucasian-male-young",max(0,1-sum(w for k,w in m.items() if "male" in k)));return m
# ---------------------------------------------------------------- textures
def pic(p,size=S,mode="RGB"): Image.MAX_IMAGE_PIXELS=None;return np.asarray(Image.open(p).convert(mode).resize((size,size),Image.LANCZOS)).astype("f4")/255
def tolin(x): return np.where(x<=.04045,x/12.92,((x+.055)/1.055)**2.4)
def tos(x): return np.where(x<=.0031308,x*12.92,1.055*np.clip(x,1e-6,None)**(1/2.4)-.055)
def diffuse(path):
    d=os.path.dirname(path);f=[x for x in glob.glob(d+"/*.png")+glob.glob(d+"/*.jpg") if not any(k in os.path.basename(x).lower() for k in("normal","_ao","spec","bump","_nm","rough","metal","disp"))];f.sort(key=lambda x:(0 if "diff" in x.lower() else 1,-os.path.getsize(x)));return f[0] if f else None
def normalmap(path): f=[x for x in glob.glob(os.path.dirname(path)+"/*.*") if any(k in os.path.basename(x).lower() for k in("normal","_nm")) and x.lower().endswith((".png",".jpg"))];return f[0] if f else None
def regions(px,T_y):
    """top, legs or inner for every vertex: whole pieces below the hip are legs; what lies under a jacket is inner."""
    l=px.parts();r=np.zeros(len(l),int);n=l.max()+1
    for c in np.unique(l):
        m=l==c;y=T_y[m]
        if y.min()<.62 and y.max()<1.16: r[m]=1
        elif y.max()<1.12 and y.min()>.84: r[m]=1          # belt, buckle, pocket flaps of the trousers
    if not (r==1).any() and T_y.min()<.62 and T_y.max()>1.2:       # shirt and trousers sewn together: go by the pieces of the pattern
        import scipy.sparse as sp,scipy.sparse.csgraph as cg
        f=px.f;e=np.vstack([f[:,[0,1]],f[:,[1,2]],f[:,[2,3]]]);l=cg.connected_components(sp.coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),shape=(len(T_y),)*2))[1]
        for c in np.unique(l):
            m=l==c;y=T_y[m]
            if y.min()<.70 or (y.max()<1.10 and y.min()>.90 and y.mean()<1.06): r[m]=1
    return r,l
FLAT={"toigo_long_full_skirt":.16,"female_elegantsuit01":.40,"male_casualsuit03":.65,"male_casualsuit01":.9}
def grey(path,px,reg,size=S):
    """Only light and dark of the cloth remain, each region around the same middle value; printed logos are painted over."""
    import bake
    f=diffuse(path)
    if not f: return np.full((size,size),.45,"f4")
    c=pic(f,size);L=tolin(c)@np.array([.3,.6,.1]);o=np.zeros((size,size));cov=np.zeros((size,size),bool);t=F.quads2tris(px.f);uv=px.uv%1.0000001
    for k in np.unique(reg):
        q=t[(reg[t]==k).all(1)]
        if not len(q): continue
        m=bake.maps(uv,q,[np.zeros((len(uv),3))],size)[1][::-1];a=L.copy();sat=c.max(2)-c.min(2);hue=np.arctan2(c[...,1]-c[...,2],c[...,0]-c[...,1]);med=np.median(hue[m]);off=(np.abs(np.angle(np.exp(1j*(hue-med))))>.9)&(sat>.16)&m
        bright=m&(np.abs(a-np.median(a[m]))>np.median(a[m])*1.2)&(sat<.25) if off.sum()>800 else np.zeros_like(m);bad=gblur((off|bright).astype("f4"),2.5)>.12
        if k==0 and off.sum()>800:
            g=m&~bad;w=gblur(g.astype("f4"),14);fill=gblur(a*g,14)/np.maximum(w,1e-4);r=np.random.RandomState(1).rand(size,size);a=np.where(bad&m,fill*(.96+.08*r),a)
        v=a/max(np.median(a[m]),1e-4);v=.42*np.clip(v,.34,2.3)**((.85 if k!=1 else .8)*FLAT.get(os.path.basename(path),1));o[m]=v[m];cov|=m
    return bake.pad(o[...,None],cov)[...,0]
def skinbase(k):
    sex={"m":"male","f":"female"}[k[0]];age={"y":"young","m":"middleage","o":"old"}[k[2]];P=f"{A}/sys/skins";g=lambda tone:[x for x in glob.glob(f"{P}/{age}_{ {'light':'caucasian','dark':'african'}[tone] }_{sex}/*.png")][0];a,b=tolin(pic(g("light"),2048)),tolin(pic(g("dark"),2048));o=a**.68*b**.32;y,x=np.mgrid[0:2048,0:2048]/2048.;m=gblur(((y<.80)&(x<.545)).astype("f4"),22)[...,None];plain=np.stack([gblur(np.minimum(o[...,i],np.quantile(o[...,i],.9)),110) for i in range(3)],-1);return o*(1-m)+plain*m      # clothes cover the trunk: no anatomy needed there
def headuv():
    """Square of the skin picture that holds the head, and the head faces."""
    v,vt,f,fuv,g,names=F.base();return np.array([.585,.095]),np.array([1.0,.840])
def faceuv(uv): a,b=headuv();return (uv-a)/(b-a)
def face_picture(n,base):
    """The photographed face at full size, with this person's beard, moustache, hairline and make-up painted on."""
    import bake
    w=WHO["Guard"] if n.startswith("Guard") else WHO[n];a,b=headuv();Z=base.shape[0];x0,x1=int(a[0]*Z),int(b[0]*Z);y0,y1=int((1-b[1])*Z),int((1-a[1])*Z);im=np.stack([np.asarray(Image.fromarray(base[y0:y1,x0:x1,i].astype("f4")).resize((S,S),Image.BICUBIC)) for i in range(3)],-1)
    sp=spec_of(n);sp["lid"]=.0;p,skinf,D,lip,Ey,G,k=Wf.geometry(dict(mix=sp["mix"],lid=0,warm=0),sp["s"]);v,vt,f,fuv,g,names=F.base();hf=f[g==0][:,::-1];ht=fuv[g==0][:,::-1];keep=(Wf.cutline(p)>-.03)[hf].all(1);hf,ht=hf[keep],ht[keep]
    key=np.stack([hf.ravel(),ht.ravel()],1);u,inv=np.unique(key,axis=0,return_inverse=True);uv=faceuv(vt[u[:,1]]);(P,L2),m=bake.maps(uv,F.quads2tris(inv.reshape(hf.shape)),[p[u[:,0]],lip[u[:,0]]],S);P,L2,m=P[::-1],L2[::-1],m[::-1];q=P[m];x,y,z=q.T;ax=abs(x);c=im[m].copy();front=Wf.st(.055,.075,z)
    lw=Wf.st(.16,.42,L2[m][:,0])*(z>.06);my=np.average(y,weights=lw+1e-9);hc=lin(w["hc"]);r=np.random.RandomState(len(n)*7+3);strand=.55+.45*np.sin(x*5200+1.5*np.sin(y*900)+r.rand()*6)*np.sin(y*2100+x*1700);hairy=.60+.40*noise(q,2600,11)
    if w["stub"]:
        b_=Wf.st(.026,.004,y-.10*np.maximum(ax-.030,0)*-3)*Wf.st(-.085,-.055,y)*Wf.st(-.012,.018,z)*(1-lw);b_=np.maximum(b_,Wf.st(.030,.020,ax)*np.exp(-((y-my-.011)/.009)**2)*front*.9);b_*=w["stub"]*(.42+.30*hairy);c*=(1-b_*.62)[:,None];c+=(hc*.8+.012)*(b_*.10)[:,None]
    if w["mou"]:
        d=(y-(my+.0125-.10*np.maximum(ax-.012,0)));t=np.exp(-(np.abs(d)/(.0062-.05*np.maximum(ax-.018,0)))**3)*Wf.st(.033,.026,ax)*front*(1-.45*np.exp(-(ax/.0022)**2));t*=w["mou"]*(.80+.20*strand);c=c*(1-t*.94)[:,None]+hc*(.55+.5*strand)[:,None]*(t*.94)[:,None]
    ear=Wf.st(.062,.072,ax)*Wf.st(-.036,-.026,z)*Wf.st(.034,.022,z)*Wf.st(.000,.012,y)*Wf.st(.088,.076,y);sc=Wf.hairline(q)*(1-ear);kk=.80 if w["sex"]=="m" or w.get("hair") else .0;c=c*(1-sc*kk)[:,None]+hc*(.7+.3*hairy)[:,None]*(sc*kk)[:,None]
    if w.get("lips"): lc=lin(w["lips"])/np.maximum(lin(w["tone"]),1e-3)*np.median(c[(lw<.05)&(y>0)&(y<.03)&(z>.06)],0);c+=(lc*(c@[.3,.6,.1]/max((c@[.3,.6,.1])[lw>.5].mean(),1e-4))[:,None]-c)*(lw*.62)[:,None]
    if w.get("liner"):
        from scipy.spatial import cKDTree
        for S_ in "LR":
            e=Ey[S_];h_=np.unique(G(f"helper-{S_.lower()}-eyelashes-1"));d,_=cKDTree(p[h_]).query(q);near=(x*e[0]>0)&(z>.045);t=Wf.st(.0030,.0008,d)*near*w["liner"]*.8;sh=Wf.st(.011,.003,np.hypot((x-e[0])*.6,y-e[1]-.006))*near*(y>e[1])*w["liner"]*.28;c*=(1-t*.9)[:,None]*(1-sh)[:,None]
    if w.get("grease"): t=np.exp(-((ax-.046)/.016)**2-((y-.018)/.006)**2)*(x>0)*Wf.st(-.1,.5,noise(q*[1,2.6,1],260,8))*.6;c*=(1-t)[:,None]
    im[m]=c;return im
def textures():
    L=[np.ones((S,S,3),"f4")*.5 for _ in range(GRID*GRID)];N=[np.dstack([np.full((S,S),.5),np.full((S,S),.5),np.ones((S,S))]).astype("f4") for _ in range(16)];v=mh.morph(F.base()[0],{"caucasian-male-young":1});L[0][:]=1;half=S//2
    def nm(path,size):
        f=normalmap(path)
        return pic(f,size) if f else np.dstack([np.full((size,size),.5),np.full((size,size),.5),np.ones((size,size))])
    for k,i in LAYER.items():
        p=asset("cloth",k);px=Proxy(p);vv=v if CLOTH[k][1].find("female")<0 and k not in("fullskirt",) else mh.morph(F.base()[0],{"caucasian-female-young":1});y=px.place(vv)[px.src][:,1];lo,hi=vv[:13380,1].min(),vv[:13380,1].max();reg,_=regions(px,(y-lo)/(hi-lo)*1.8);L[i]=np.repeat(tos(grey(p,px,reg))[...,None],3,2);N[i]=nm(p,S);print(k,np.bincount(reg),flush=True)
    for k,(n,i,q) in SHOES.items():
        p=asset("shoe",k);f=diffuse(p);im=pic(f,half) if f else np.ones((half,half,3))*.75
        if k in("cap","glasses"): g=tolin(im)@np.array([.3,.6,.1]);im=np.repeat(tos(np.clip(g/max(np.median(g),1e-3)*.5,0,1))[...,None],3,2)
        r,c=q//2,q%2;L[i][r*half:(r+1)*half,c*half:(c+1)*half]=im;N[i][r*half:(r+1)*half,c*half:(c+1)*half]=nm(p,half)
    e=pic(f"{A}/sys/eyes/materials/brown_eye.png",half);g_=(e@[.3,.6,.1])[...,None];k_=np.clip((e.max(2)-e.min(2)-.12)/.2,0,1)[...,None];e=e*(1-k_*.75)+g_*[1.25,.92,.66]*k_*.75;L[MISC][:half,:half]=e;L[MISC][:half,half:]=pic(diffuse(asset("teeth",0)),half);L[MISC][half:,:half]=pic(diffuse(asset("tongue",0)),half);L[MISC][half:,half:]=1
    base={k:skinbase(k) for k in SKINS}
    for k,i in BODYSKIN.items(): L[i]=tos(np.stack([np.asarray(Image.fromarray(base[k][...,j].astype("f4")).resize((S,S),Image.BOX)) for j in range(3)],-1))
    for n,i in FACE.items(): w=WHO["Guard"] if n.startswith("Guard") else WHO[n];L[i]=tos(face_picture(n,base[w["skinmap"]]));print("face",n,flush=True)
    def sheet(a,g): return np.vstack([np.hstack(a[r*g:(r+1)*g]) for r in range(g)])
    Image.fromarray((np.clip(sheet(L,GRID),0,1)*255+.5).astype("u1")).save(f"{TEX}/People_Colour.jpg",quality=91,subsampling=0);Image.fromarray((np.clip(sheet(N,4),0,1)*255+.5).astype("u1")).save(f"{TEX}/People_Normal.jpg",quality=92,subsampling=0)
    hs=[np.zeros((S,S,4),"f4") for _ in range(12)]
    for k,i in HL.items(): a=pic(diffuse(asset("hair",k)),S,"RGBA");l=tolin(a[...,:3])@np.array([.3,.6,.1]);m=a[...,3]>.5;v_=np.clip(l/max(l[m].mean(),1e-4)*.42,0,1)**.8;hs[i-64]=np.dstack([np.repeat(tos(v_)[...,None],3,2),a[...,3]])
    cell=S//4
    for j,(k,n) in enumerate(BROWS.items()): hs[BROW-64][(j//4)*cell:(j//4+1)*cell,(j%4)*cell:(j%4+1)*cell]=np.dstack([np.ones((cell,cell,3))*.5,pic(diffuse(asset(k.split(":")[0],k.split(":")[1])),cell,"RGBA")[...,3]])
    g=np.vstack([np.hstack(hs[r*4:(r+1)*4]) for r in range(3)]);Image.fromarray((np.clip(g,0,1)*255+.5).astype("u1"),"RGBA").save(f"{TEX}/People_Hair.png",optimize=True)
BROWS={f"brow:eyebrow{i:03d}":i for i in(1,2,3,4,5,6,7,8,9,10,11,12)};BROWS.update({"lash:eyelashes01":13,"lash:eyelashes02":14,"lash:eyelashes03":15,"lash:eyelashes04":16});CELL={k:j for j,k in enumerate(BROWS)}
# ---------------------------------------------------------------- building a person
class Person:
    def __init__(s,n,spec=None):
        s.name=n;s.w=WHO["Guard"] if n.startswith("Guard") else WHO[n];s.sp=sp=spec or spec_of(n);s.mhv=mh.morph(F.base()[0],sp["mix"]);hero=n in Wd.CAST;s.B=Wd.dress(n,1,spec) if hero else Body(dict(sp,id=n,legs=dict(fabric=COTTON)));s.hero=hero
        r=s.B.r;s.r=r;s.G=r["G"];s.s=r["s"];u=mh.to_unity(s.mhv);s.foot=(u-r["src"])[0];s.parts=[]
    def pose(s,p_mh,W):
        """From the modelling pose into the game's rest pose, limb by limb, exactly as the body went."""
        u=mh.to_unity(p_mh)-s.foot;o=np.zeros_like(u)
        for j,b in enumerate(F.BONES):
            k=W[:,j:j+1]
            if (k>0).any(): o+=k*s.G[b][2](u)
        return o
    def add(s,V,f,W,col,kind,rough,name,uv,layer):
        s.parts.append(dict(V=V,f=f,W=W,col=np.broadcast_to(np.asarray(col,float),(len(V),3)).copy(),fab=np.broadcast_to(np.asarray(kind,float),(len(V),)).copy(),rough=np.broadcast_to(np.asarray(rough,float),(len(V),)).copy(),name=name,cut=V.copy(),uv=np.column_stack([uv,np.broadcast_to(layer,(len(V),))])))
    def garment(s,key,tint,kind,rough,hide):
        px=Proxy(asset("cloth",key));V=s.pose(px.place(s.mhv),px.carry(s.r["W"]))[px.src];W=px.carry(s.r["W"])[px.src];reg,l=regions(px,V[:,1]/s.s);y=s.B.v[:,1]/s.s
        if key=="overalls":
            for c in np.unique(l): reg[l==c]=int(V[l==c][:,1].min()<.62*s.s or V[l==c][:,1].max()<1.0*s.s or ((l==c).sum()<400 and V[l==c][:,2].mean()>.02))
        hide|={i for i in px.gone if i>=len(y) or ("legs" in tint and "top" in tint) or ("legs" in tint and y[i]<.97) or ("top" in tint and y[i]>.90)};names=["top","legs","inner"]
        if "inner" in tint:      # pieces that lie closer to the body than the coat around them
            big=max((c for c in np.unique(l[reg==0])),key=lambda c:(l==c).sum());body=s.B.v;from_=T_.cKDTree(body) if hasattr(T_,"cKDTree") else None
            for c in np.unique(l[reg==0]):
                m=l==c;x=V[m]
                if c!=big and abs(x[:,0]).max()<.16*s.s and x[:,2].mean()>.02 and (x[:,1].max()-x[:,1].min())>.06: reg[m]=2
        col=np.ones((len(V),3));use=np.ones(len(V),bool)
        for i,k in enumerate(names):
            if k in tint: col[reg==i]=lin(tint[k])/.42*.97
            elif k=="inner": col[reg==i]=lin(tint.get("top","#888888"))/.42
            else: use[reg==i]=False
        kd=np.where(reg==1,DENIM if tint.get("legs") in(JEANS,DARKJ,"#3c5070") else COTTON,np.where(reg==2,COTTON,kind));ro=np.where(reg==1,.88,np.where(reg==2,.9,rough));f=px.f[use[px.f].all(1)];return V,f,W,col,kd,ro,px,use
    def dress(s):
        w=s.w;hide=set();over=w.get("over",{})
        for i,(key,tint,kind,rough) in enumerate(w["wear"]):
            V,f,W,col,kd,ro,px,use=s.garment(key,tint,kind,rough,hide)
            f,(V,W,col,kd,ro,uv),_=compact(f,V,W,col,kd[:,None],ro[:,None],px.uv);name="top" if "top" in tint and "legs" not in tint else "legs" if "legs" in tint and "top" not in tint else "suit"
            if i==1 and over.get("legs"): V=V-vsm(V,f)*.012*s.s*step(.93*s.s,1.0*s.s,V[:,1])[:,None]       # trousers go under a hanging shirt
            if i==1 and over.get("top"): V=V+vsm(V,f)*.009*s.s*step(.90*s.s,1.0*s.s,V[:,1])[:,None]         # a skirt closes over the blouse
            s.add(V,f,W,col,kd[:,0],ro[:,0],name,uv,LAYER[key])
        k,tint=w["shoes"];px=Proxy(asset("shoe",k));V=s.pose(px.place(s.mhv),px.carry(s.r["W"]));W=px.carry(s.r["W"]);hide|=px.gone
        for S_ in "LR":       # the sole stands on the ground, whatever the ankle of this body is
            m=(V[:,0]<0)==(S_=="L");a=s.G["Foot"+S_][1][1];lo=V[m][:,1].min();y=V[m][:,1];V[m,1]=np.where(y<a,a-(a-y)*(a-.001)/(a-lo),y)
        for b in("Foot","Toe"):
            pass
        low=min(p["V"][:,1].min() for p in s.parts);f_=px.f
        if low<.14*s.s: y=V[px.src][:,1];f_=f_[(y[f_]<max(low+.035*s.s,.085*s.s)).all(1)]      # socks stay inside the trousers
        _,lay,q=SHOES[k];s.add(V[px.src],f_,W[px.src],lin(tint),LEATHER if k not in("white","blue","grey") else NYLON,.55 if k not in("white","blue","grey") else .7,"shoe",quad(px.uv,q),lay);s.skin(hide)
    def skin(s,hide):
        """Everything of the body that no garment covers, in this person's tone; the head has its own mesh."""
        v,vt,f,fuv,g,names=F.base();r=s.r;f=r["f"];uvf=r["fuv"];hp=r["hp"];gone=np.zeros(len(r["v"]),bool);gone[[i for i in hide if i<len(gone)]]=True;ok=~gone[f].all(1);V0=s.B.v
        if s.hero: ok&=(s.B.T>.12)[f].all(1)
        else: ok&=(Wf.cutline(V0-hp)<.030)[f].all(1)
        f,uvf=f[ok],uvf[ok];key=np.stack([f.ravel(),uvf.ravel()],1);u,inv=np.unique(key,axis=0,return_inverse=True);V=V0[u[:,0]].copy();W=r["W"][u[:,0]].copy();uv=vt[u[:,1]];skinmap=s.w.get("bodyskin") or s.w["skinmap"]
        if s.hero: tone=Wd.complexion(s.name,r["head"])
        else:
            tone=lin(s.w["tone"])*.88;h=step(-.040,-.008,Wf.cutline(V-hp))[:,None];W=W*(1-h);W[:,F.IX["Head"]]+=h[:,0];f2=inv.reshape(f.shape);X=np.hstack([V,W,uv,vsm(V,f2)]);f2,X=clip(f2,X,Wf.cutline(X[:,:3]-hp)+.002);nW=W.shape[1];V,W,uv=X[:,:3],X[:,3:3+nW],X[:,3+nW:5+nW];V=V-X[:,-3:]*(.0016*step(-.022,-.010,Wf.cutline(V-hp)))[:,None];inv=f2
        for S_ in "LR":      # inside a long sleeve the wrist is slimmer than the cuff, also when the hand bends
            a_,b_=s.G["Forearm"+S_][1],s.G["Hand"+S_][1];d_=b_-a_;L_=d_@d_;c_=[(p["V"][p["W"][:,[F.IX[k+S_] for k in("Forearm","ForearmTwist","Hand")]].sum(1)>.6]-a_)@d_/L_ for p in s.parts if p["name"] in("top","suit")];end=max((x.max() for x in c_ if len(x)),default=0)
            if end<.75: continue
            t_=(V-a_)@d_/L_;m_=(W[:,[F.IX[k+S_] for k in("UpperArm","Forearm","ForearmTwist","Hand")]].sum(1)>.5);k_=1-.30*(1-step(end-.03,end+.14,t_));ax_=a_+np.outer(t_,d_);V=np.where(m_[:,None],ax_+(V-ax_)*k_[:,None],V)
        if hide:      # where skin goes under a cuff or a collar it sinks a little, so nothing breaks through the edge
            h_=np.array([i for i in hide if i<len(V0)]);d=cKDTree(V0[h_]).query(V)[0];V=V-vsm(V,inv if inv.ndim==2 else inv.reshape(f.shape))*(.0055*(1-step(.004,.035,d)))[:,None]
        s.add(V,inv if inv.ndim==2 else inv.reshape(f.shape),W,tone/MEAN[skinmap]*1.0,SKIN,.55,"hands" if s.hero else "skin",uv,BODYSKIN[skinmap])
    def extras(s):
        """Scarf, jewellery, watch and bag strap come from the tailor of the first version; they are painted, not photographed."""
        import women;w=s.w
        if s.hero:
            s.parts+=[dict(p,uv=np.zeros((len(p["V"]),3)),fab=np.broadcast_to(np.asarray(p["fab"],float),(len(p["V"]),)).copy()) for p in s.B.parts if p["name"]=="neck"];return
        if w.get("bag"): s.strap(np.array([.205,.925,0])*s.s,np.array([-.085,1.425,0])*s.s)
        need=w.get("scarf") or w.get("jewel") or w.get("watch")
        if need:
            src=w.get("scarf") or s.name;(women.WOMEN.get(src) or women.STREET[src][0])["jewel"]=w.get("jewel",());B=women.dress_her(src,1);take={"scarf","lining"} if w.get("scarf") else set();take|={"jewel"} if w.get("jewel") else set()
            for p in B.parts:
                if p["name"] in take or (w.get("watch") and p["name"] in("watch","strap","lens")): s.parts.append(dict(p,uv=np.zeros((len(p["V"]),3)),fab=np.broadcast_to(np.asarray(p["fab"],float),(len(p["V"]),)).copy()))
        if w.get("badge"):
            n0=len(s.B.parts);t=next(p for p in s.parts if p["name"]=="suit");s.B.top=T_.Surf(t["V"],t["f"],t["W"]);s.B.topmesh=(t["V"],t["f"],t["W"],np.zeros(len(t["V"])))
            for a in((-.098,1.385,.032,.034,"#b59a4f"),(.098,1.37,.060,.016,"#c9c6bb")): patch(s.B,a[:2],a[2],a[3],a[4],METAL,.4,.006,4,4)
            s.parts+=[dict(p,uv=np.zeros((len(p["V"]),3)),fab=np.broadcast_to(np.asarray(p["fab"],float),(len(p["V"]),)).copy()) for p in s.B.parts[n0:]]
    def strap(s,a,b,half=.016):
        """Bag strap: a loop in the plane from hip to far shoulder, pulled tight round whatever is worn."""
        c=[p for p in s.parts if p["name"] in("top","suit")];V=np.vstack([p["V"] for p in c]);W=np.vstack([p["W"] for p in c]);body=(W[:,[F.IX[k+S_] for k in("UpperArm","Forearm","ForearmTwist","Hand") for S_ in "LR"]].sum(1)<.35);V,W=V[body],W[body];d=(b-a)/np.linalg.norm(b-a);z=np.array([0,0,1.]);n=np.cross(d,z);m=(a+b)/2;q=V-m;near=abs(q@n)<.028;u=np.stack([q@d,q@z],1);t=np.linspace(0,2*np.pi,73)[:-1];R=[]
        for k in t: e=np.array([np.cos(k),np.sin(k)]);r_=u@e;ok=near&(r_>.93*np.linalg.norm(u,axis=1));R.append(r_[ok].max() if ok.any() else np.nan)
        R=np.array(R);g=np.isfinite(R);R=np.interp(t,t[g],R[g],period=2*np.pi);R=np.maximum(R,(np.roll(R,1)+np.roll(R,-1))/2);R=(np.roll(R,1)+R*2+np.roll(R,-1))/4+.006;X=[]
        for o,h in((0,-half),(.0035,-half*.9),(.0035,half*.9),(0,half)): X.append(m+((R+o)*np.cos(t))[:,None]*d+((R+o)*np.sin(t))[:,None]*z+n*h)
        X=np.stack(X,1).reshape(-1,3);f=np.array([[i*4+j,((i+1)%72)*4+j,((i+1)%72)*4+j+1,i*4+j+1] for i in range(72) for j in range(3)]);out=X-np.repeat(m[None],len(X),0)
        if (T_.vnorm(X,f)*out).sum()<0: f=f[:,::-1]
        s.add(X,f,W[cKDTree(V).query(X)[1]],lin("#2b1a13"),LEATHER,.4,"band",np.zeros((len(X),2)),0)
    def settle(s,names=("strap","jewel","patch","watch")):
        c=[p for p in s.parts if p["name"] in("top","suit","legs")];V=np.vstack([p["V"] for p in c]);N=np.vstack([vsm(p["V"],p["f"]) for p in c]);t=cKDTree(V)
        for p in s.parts:
            if any(k in p["name"] for k in names) and p["V"].shape[0]<4000:
                for _ in range(3): d,i=t.query(p["V"]);h=((p["V"]-V[i])*N[i]).sum(1);p["V"]=p["V"]+N[i]*np.where(d<.06,np.maximum(.006-h,0),0)[:,None]
    def head(s,face):
        """Skin, eyes, lashes, brows, teeth, hair. Expressions are the MakeHuman targets, carried to every proxy."""
        w=s.w;sp=s.sp;p,skinf,D,lip,Ey,G,k=Wf.geometry(dict(mix=sp["mix"],lid=.35 if w["sex"]=="m" else .15,warm=.12),s.s);D=dict(D);names=list(D);v,vt,f,fuv,g,gn=F.base();P=[];me=(Ey["L"]+Ey["R"])/2;tone=lin(w["tone"])*.88/MEAN[w["skinmap"]]
        hv=mh.morph(v,sp["mix"]);B_=mh.skeleton(hv);q0=mh.to_unity((B_["eye.L"][0]+B_["eye.R"][0])/2);L=lambda a:(mh.to_unity(a)-q0)*k+np.array([0,.064,.095]);rest=p-L(hv)
        def put(V,f_,col,kind,ro,uv,lay,sh,alpha=0.,n=None): P.append(dict(V=V,f=f_,col=np.broadcast_to(np.asarray(col,float),(len(V),3)).copy(),kind=np.full(len(V),float(kind)),rough=np.full(len(V),float(ro)),uv=np.column_stack([uv,np.broadcast_to(np.asarray(lay,float),(len(V),))]),sh=sh,a=np.full(len(V),alpha),n=n))
        hf=f[g==0][:,::-1];ht=fuv[g==0][:,::-1];t3=hf[:,0]==hf[:,1];hf[t3]=np.roll(hf[t3],-1,1);ht[t3]=np.roll(ht[t3],-1,1);keep=(Wf.cutline(p)>-.045)[hf].all(1);hf,ht=hf[keep],ht[keep]
        if w.get("scarf"): z=p[hf].mean(1);keep=~((np.hypot(z[:,0]*1.30,(z[:,1]-.038)*.83)>.088)|(z[:,2]<.015));hf,ht=hf[keep],ht[keep]
        key=np.stack([hf.ravel(),ht.ravel()],1);u,inv=np.unique(key,axis=0,return_inverse=True);i=u[:,0];nn=T_.vnorm(p,f[g==0][:,::-1]);ear=np.where((abs(p[i][:,0])>.072)&(p[i][:,2]<.030)&(p[i][:,2]>-.032)&(p[i][:,1]>.005)&(p[i][:,1]<.085),.55,0.)
        uv_=vt[u[:,1]];fu=faceuv(uv_);infa=((fu>-.001)&(fu<1.001)).all(1);X=np.hstack([p[i],nn[i],ear[:,None],np.where(infa[:,None],fu,uv_)]+[D[n][i] for n in names]+[infa[:,None].astype(float)]);f2,X=clip(inv.reshape(hf.shape),X,-.016-Wf.cutline(X[:,:3]));lay_=np.where(X[:,-1]>.5,FACE[face],BODYSKIN[w["skinmap"]])
        put(X[:,:3],f2,tone,SKIN,.55,X[:,7:9],lay_,{n:X[:,9+3*j:12+3*j] for j,n in enumerate(names)},n=X[:,3:6]/np.linalg.norm(X[:,3:6],axis=1,keepdims=True));P[-1]["a"]=X[:,6]
        def proxy(path,col,kind,ro,lay,uvmap,move=True,two=False,out=0.,drop=None):
            px=Proxy(path)
            if drop is not None: px.f=px.f[~drop(px)[px.f].any(1)]
            V=(L(px.place(hv))+px.carry(rest))[px.src];sh={n:px.carry(D[n])[px.src] for n in names} if move else {};f_=px.f;uv=uvmap(px.uv);f_,(V,uv,*q_),ix=compact(f_,V,uv,*sh.values());sh=dict(zip(sh,q_));nv=weld(V,T_.vnorm(V,f_))
            if out: V=V+nv*out
            if two: n0=len(V);V=np.vstack([V,V]);nv=np.vstack([nv,nv]);f_=np.vstack([f_,f_[:,::-1]+n0]);uv=np.vstack([uv,uv]);sh={n:np.vstack([a,a]) for n,a in sh.items()}
            put(V,f_,col,kind,ro,uv,lay,sh,n=nv);return P[-1]
        e=proxy(asset("eyes",0),(1.,1.,1.),RUBBER,.07,MISC,lambda a:quad(a,0),move=False,drop=lambda px:(px.uv[:,0]>.86)&(px.uv[:,1]<.14));l_=e["V"][:,0]<0
        for n,(a_,ax_) in Wf.GAZE.items():
            d=np.zeros_like(e["V"]);a_=np.radians(a_);c_,s_=np.cos(a_),np.sin(a_);R=np.array([[c_,0,s_],[0,1,0],[-s_,0,c_]]) if ax_=="y" else np.array([[1,0,0],[0,c_,-s_],[0,s_,c_]])
            for m,S_ in((l_,"L"),(~l_,"R")): c0=e["V"][m].mean(0)*[1,1,0]+[0,0,Ey[S_][2]];q=e["V"][m]-c0;d[m]=q@R.T-q
            e["sh"][n]=d
        names2=names+list(Wf.GAZE);proxy(asset("teeth",0),(.80,.78,.74),RUBBER,.25,MISC,lambda a:quad(a,1));proxy(asset("tongue",0),(.8,.7,.7),SKIN,.4,MISC,lambda a:quad(a,2))
        hc=lin(w["hc"]);proxy(asset("brow",w["brow"]),hc*1.3+.004,HAIR,.6,BROW,lambda a:cell(a,CELL["brow:"+w["brow"]]),out=.0006);la="eyelashes01" if w["sex"]=="m" else "eyelashes02";proxy(asset("lash",la),(.02,.015,.012),HAIR,.6,BROW,lambda a:cell(a,CELL["lash:"+la]),two=True)
        if w.get("hair") and not w.get("cap"):
            h=proxy(asset("hair",w["hair"]),hc/.42*1.25,HAIR,.5,HL[w["hair"]],lambda a:a,move=False,two=True);c0=np.array([0,.03,.0]);o=h["V"]-c0;o/=np.linalg.norm(o,axis=1,keepdims=True);nn_=h["n"]*.35+o*.8;h["n"]=nn_/np.linalg.norm(nn_,axis=1,keepdims=True);h["kindname"]="hair"
        elif w.get("cap"):
            proxy(asset("hair","short01"),hc/.42*1.2,HAIR,.5,HL["short01"],lambda a:a,move=False,two=True);c=proxy(asset("shoe","cap"),lin(w["cap"])/.5,COTTON,.92,15,lambda a:quad(a,2),move=False,out=.004)
        if w.get("beret"): V,f_=beret(p);put(V,f_,lin(w["beret"]),COTTON,.95,np.zeros((len(V),2)),0,{})
        if w.get("glasses"): proxy(asset("shoe","glasses"),lin(w["glasses"])/.5,RUBBER,.3,15,lambda a:quad(a,3),move=False,two=True)
        return P,names2
def beret(p):
    """Police beret: a headband on the brow line and a soft crown pulled over the right ear."""
    a=np.linspace(0,2*np.pi,41)[:-1];q=p[np.hypot(p[:,0],p[:,2])<.2];crown=q[:,1].max();band=q[abs(q[:,1]-(crown-.062))<.006];rx=abs(band[:,0]).max()+.005;z0,z1=band[:,2].min()-.005,band[:,2].max()+.005;rz=(z1-z0)/2;cz=(z0+z1)/2;rows=[]
    for t,(h,k) in enumerate(((-.066,1.),(-.048,1.01),(-.042,1.13),(-.026,1.20),(-.008,1.12),(.006,.86),(.011,.45),(.012,.02))):
        x=np.sin(a)*rx*k;z=np.cos(a)*rz*k+cz;lean=max(0,t-1.5)*.0035;rows.append(np.stack([x+lean,crown+h+np.cos(a)*.008*(1 if t<2 else .5)-np.maximum(np.sin(a),0)*(.016 if 2<=t<5 else 0),z],1))
    V=np.vstack(rows);f=T_.grid(40,8,True) if False else np.array([[r*40+j,(r+1)*40+j,(r+1)*40+(j+1)%40,r*40+(j+1)%40] for r in range(7) for j in range(40)])
    if (T_.vnorm(V,f)*(V-[0,crown-.05,cz])).sum()<0: f=f[:,::-1]
    return V,f
def quad(uv,q): r,c=q//2,q%2;return np.column_stack([(c+np.clip(uv[:,0],.002,.998))/2,(1-r+np.clip(uv[:,1],.002,.998))/2])
def cell(uv,j): r,c=j//4,j%4;return np.column_stack([(c+np.clip(uv[:,0],.004,.996))/4,(3-r+np.clip(uv[:,1],.004,.996))/4])
def weld(V,N):
    """Seams of the picture must not show as creases."""
    _,i=np.unique(np.round(V,5),axis=0,return_inverse=True);i=i.ravel();o=np.zeros((i.max()+1,3));np.add.at(o,i,N);o=o[i];return o/np.maximum(np.linalg.norm(o,axis=1,keepdims=True),1e-9)
def vsm(V,f): return weld(V,T_.vnorm(V,f))
# mean linear colour of each blended skin on cheek and arm; tones are given relative to it
MEAN={}
def means():
    p=f"{os.path.dirname(os.path.abspath(__file__))}/people_means.npy"
    if os.path.exists(p): d=np.load(p)
    else: d=np.stack([np.median(skinbase(k)[900:1100,500:700].reshape(-1,3),0) for k in SKINS]);np.save(p,d)
    MEAN.update({k:d[i] for i,k in enumerate(SKINS)})
# ---------------------------------------------------------------- writing
def shoulders(P,parts):
    """Bodies are modelled with the arms out and stand with them down, which squares the shoulder off. Lower the arms here, round the cap as a hanging arm
    would, and carry the correction back into the modelling pose, so the rig stays as it is."""
    s=P.s
    for p in parts:
        V=p["V"];W=p["W"];p["V"]=V=V.copy()
        for S_,sg in(("L",-1),("R",1)):
            R_,a,_=P.B.G["UpperArm"+S_];rest=P.r["R"]["UpperArm"+S_];arm=sum(W[:,F.IX[b+S_]] for b in("UpperArm","Forearm","ForearmTwist","Hand"));near=(np.linalg.norm(V-a,axis=1)<.24*s)&(V[:,0]*sg>.07*s)
            if not near.any(): continue
            v=V[near];w=np.clip(arm[near],0,1)[:,None];low=(v-a)@R_+rest;q=v*(1-w)+low*w;ex=q[:,0]*sg-rest[0]*sg;up=q[:,1]-rest[1];out=p["name"] in("hands","skin");lim=(.050 if out else .060)*s;fade=step(-.20*s,-.07*s,up)
            n=np.where(ex>lim,lim+(ex-lim)*.30,ex);top_=.060*s*np.sqrt(np.clip(1-(np.maximum(n,0)/(.084*s))**2,0,1))+.006*s;y=np.where((ex>-.01*s)&(up>top_),top_+(up-top_)*.25,up);d=np.zeros_like(q);d[:,0]=(n-ex)*sg*fade;d[:,1]=(y-up)*fade
            M=np.eye(3)[None]*(1-w)[:,:,None]+R_.T[None]*w[:,:,None];V[near]=v+np.einsum("nij,nj->ni",np.linalg.inv(M+np.eye(3)*1e-4),d)
        p["V"]=V
def light(W):
    """The crowd rig has 29 bones: finger tips follow their first joint."""
    W=W.copy()
    for S_ in "LR":
        for a,b in(("Thumb2","Thumb"),("Thumb3","Thumb"),("Index2","Index"),("Index3","Index"),("Middle2","Middle"),("Middle3","Middle"),("Ring2","RingPinky"),("Ring3","RingPinky"),("Pinky","RingPinky"),("Pinky2","RingPinky"),("Pinky3","RingPinky")): W[:,F.IX[b+S_]]+=W[:,F.IX[a+S_]];W[:,F.IX[a+S_]]=0
    return W
def merge(parts):
    K=["V","W","col","fab","rough","uv"];n=0;o={k:[] for k in K};cut=[];T=[];N=[]
    for p in parts:
        f,ar,_=compact(p["f"],p["V"],p["W"],p["col"],p["fab"][:,None],p["rough"][:,None],p["uv"],p["V"] if p.get("cut") is None else p["cut"]);t=F.quads2tris(f);t=t[np.linalg.norm(np.cross(ar[0][t[:,1]]-ar[0][t[:,0]],ar[0][t[:,2]]-ar[0][t[:,0]]),axis=1)>1e-11]
        for k,a in zip(K,ar): o[k].append(a)
        cut.append(ar[6]);T.append(t+n);N.append(vsm(ar[0],f));n+=len(ar[0])
    return {k:np.vstack(a) for k,a in o.items()},np.vstack(cut),np.vstack(T),np.vstack(N),T
BLENDER=os.environ.get("BLENDER","Z:/ultimatebigbrain/tools/blender/blender-4.5.18-windows-x64/blender.exe")
def slim(items,tag):
    """items: (V, quads, uv, target). Returns for each (triangles, source vertex, uv) with seams intact; other data is read from the source vertex."""
    import tempfile
    d=tempfile.mkdtemp();z={}
    for i,(V,f,uv,t) in enumerate(items): _,ix,inv=np.unique(np.round(V,5),axis=0,return_index=True,return_inverse=True);inv=inv.ravel();z.update({f"V{i}":V[ix],f"F{i}":inv[f],f"U{i}":uv[f][:,:,:2],f"T{i}":int(t)})
    np.savez(f"{d}/a.npz",**z);subprocess.run([BLENDER,"-b","--factory-startup","-P",os.path.join(os.path.dirname(os.path.abspath(__file__)),"blender","slim.py"),"--",f"{d}/a.npz",f"{d}/b.npz"],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True);o=np.load(f"{d}/b.npz");R=[]
    for i,(V,f,uv,t) in enumerate(items):
        v,F_,U=o[f"V{i}"],o[f"F{i}"],o[f"U{i}"];key=np.column_stack([F_.ravel(),np.round(U.reshape(-1,2),4)]);u,ix,inv=np.unique(key,axis=0,return_index=True,return_inverse=True);pos=v[F_.ravel()[ix]];tu=U.reshape(-1,2)[ix];_,src=cKDTree(np.hstack([V,uv[:,:2]*.15])).query(np.hstack([pos,tu*.15]));tri=inv.reshape(-1,3);ok=(tri[:,0]!=tri[:,1])&(tri[:,1]!=tri[:,2])&(tri[:,0]!=tri[:,2]);R.append((tri[ok],src,tu,pos))
    return R
def write_body(name,P,parts,target=0,crowd=False):
    o,cut,T3,N,Ts=merge(parts);V=o["V"];ao=Cb.occlusion(V,N,T3)
    if target and len(T3)>target:
        tot=len(T3);items=[];us=[]
        for t in Ts: u,inv=np.unique(t,return_inverse=True);q=inv.reshape(t.shape);items.append((V[u],np.hstack([q,q[:,2:3]]),o["uv"][u],max(24,int(target*len(t)/tot))));us.append(u)
        sel=[];out=[];base=0;uv=[];ps=[]
        for (t,src,tu,pos),u in zip(slim(items,name),us): out.append(t+base);sel.append(u[src]);uv.append(tu);ps.append(pos);base+=len(src)
        T3=np.vstack(out);i=np.concatenate(sel);V,N,ao,cut=np.vstack(ps),N[i],ao[i],cut[i];WW=o["W"];PV=o["V"];o={k:a[i].copy() for k,a in o.items()};o["uv"][:,:2]=np.vstack(uv)
        _,at,one_=np.unique(np.round(V,5),axis=0,return_index=True,return_inverse=True);o["W"]=WW[cKDTree(PV).query(V[at])[1]][one_.ravel()]      # both sides of a seam must move as one
    W=light(o["W"]) if crowd else o["W"];i=np.argsort(-W,1)[:,:4];w=np.take_along_axis(W,i,1);w/=np.maximum(w.sum(1,keepdims=True),1e-9);ao=.35+.65*np.clip(ao*1.15,0,1);C=o["col"]*(.55+.45*ao)[:,None];B=P.B
    b=bytearray(b"WSBD")+struct.pack("<4i",3,len(V),T3.size,len(F.BONES))
    for n in F.BONES: R,p,_=B.G[n];rb=n.encode();b+=struct.pack("<B",len(rb))+rb+np.asarray(p,"<f4").tobytes()+np.asarray(R,"<f4").tobytes()
    rest=F.rig_rest(B.s,B.spec.get("sw",1),B.spec.get("heel",0.));b+=struct.pack("<2f",B.s,B.hb)
    for n in F.BONES: b+=np.asarray(rest.get(n,[0,0,0]),"<f4").tobytes()
    b+=np.hstack([V,N,C,ao[:,None],o["fab"],o["rough"],cut,o["uv"]]).astype("<f4").tobytes()+i.astype("<u1").tobytes()+w.astype("<f4").tobytes()+T3.astype("<i4").tobytes();open(f"{Cb.OUT}/{name}.wsbd.bytes","wb").write(b);print(name,"verts",len(V),"tris",len(T3),"KB",len(b)//1024,flush=True)
def write_head(path,P,parts,names,skin,hair,target=0):
    V,N,C,A_,U,K,T=[],[],[],[],[],[],[];sh={n:[] for n in names};o=0;tot=sum(len(p["f"])*2 for p in parts)
    for p in parts:
        t=F.quads2tris(p["f"]);t=t[np.linalg.norm(np.cross(p["V"][t[:,1]]-p["V"][t[:,0]],p["V"][t[:,2]]-p["V"][t[:,0]]),axis=1)>1e-12];n=p["n"] if p["n"] is not None else T_.vnorm(p["V"],p["f"]);u=np.unique(t);inv=np.zeros(len(p["V"]),int);inv[u]=np.arange(len(u));t=inv[t]
        uu=p["uv"][u];vv=p["V"][u]
        if target and tot>target and len(t)>400: (t,src,tu,vv),=slim([(p["V"][u],np.hstack([t,t[:,2:3]]),uu,int(len(t)*target/tot))],"h");u=u[src];uu=uu[src].copy();uu[:,:2]=tu
        V.append(vv);N.append(n[u]);C.append(p["col"][u]);A_.append(p["a"][u]);U.append(uu);K.append(np.stack([p["kind"][u],p["rough"][u]],1));T.append(t+o);o+=len(u)
        for n_ in names: sh[n_].append(p["sh"][n_][u] if n_ in p["sh"] else np.zeros((len(u),3)))
    V,N,C,A_,U,K,T=(np.concatenate(a) for a in(V,N,C,A_,U,K,T));ao=Cb.occlusion(V,N,T,48);ao=np.where(K[:,0]==HAIR,.75+.25*ao,ao);C=C*(.50+.50*np.clip(ao*1.25,0,1))[:,None];k=P.s*1.01
    b=bytearray(b"WSHD")+struct.pack("<5i",4,len(V),T.size,len(sh),1)+struct.pack("<12f",0,.064,.095,.031*k,-.05,.2,*skin,*hair)+np.hstack([V,N,C,A_[:,None],U[:,:2],U[:,2:3],K]).astype("<f4").tobytes()+T.astype("<i4").tobytes()
    for n,a in sh.items(): a=np.vstack(a);q=np.round(a*1e5).clip(-32767,32767).astype("<i2");i=np.where(np.abs(q).max(1)>0)[0];b+=struct.pack("<B",len(n))+n.encode()+struct.pack("<i",len(i))+i.astype("<i4").tobytes()+q[i].tobytes()
    os.makedirs(os.path.dirname(path),exist_ok=True);open(path,"wb").write(b);print(os.path.basename(path),"verts",len(V),"tris",len(T),"KB",len(b)//1024,flush=True)
def asbody(P,H_):
    """Head parts as body parts, for the distance meshes."""
    o=[]
    for p in H_: W=np.zeros((len(p["V"]),F.IX["Pinky3R"]+1));W[:,F.IX["Head"]]=1;o.append(dict(V=p["V"]+P.r["hp"],f=p["f"],W=W,col=p["col"],fab=p["kind"],rough=p["rough"],uv=p["uv"],cut=None,name="farhead"))
    return o
def arms(n):
    """First-person sleeves and hands, all cut on Ziad's rig so every grip and socket stays valid."""
    z=Wd.CAST["Ziad"];sp=dict(Wd.CAST[n])
    if n!="Ziad": sp.update(s=z["s"],sw=z["sw"]);sp["mix"]={**sp["mix"],"l-hand-scale-incr":.15,"r-hand-scale-incr":.15}
    P=Person(n,sp);P.dress();ok=[F.IX[b+S_] for S_ in "LR" for b in("UpperArm","Forearm","ForearmTwist","Hand","Thumb","Thumb2","Thumb3","Index","Index2","Index3","Middle","Middle2","Middle3","RingPinky","Ring2","Ring3","Pinky","Pinky2","Pinky3")];o=[]
    for p in P.parts:
        if p["name"] not in("top","suit","hands"): continue
        V,f,W,uv=p["V"],p["f"],p["W"],p["uv"]
        if p["name"]=="hands": nW=W.shape[1];N=vsm(V,f);X,f=T_.subdivide(np.hstack([V,W,p["col"],p["rough"][:,None],uv]),f);V,W=X[:,:3],X[:,3:3+nW];p=dict(p,col=X[:,3+nW:6+nW],rough=X[:,6+nW],uv=X[:,7+nW:10+nW],fab=np.full(len(V),float(SKIN)))
        keep=np.zeros(len(V),bool)
        for S_ in "LR": a,b=P.B.G["UpperArm"+S_][1],P.B.G["Forearm"+S_][1];keep|=((V-a)@(b-a)/((b-a)@(b-a))>.12)&(W[:,ok].sum(1)>.55)&(V[:,0]*(-1 if S_=="L" else 1)>0)
        f=f[keep[f].all(1)];W=W.copy()
        for S_ in "LR": m=V[:,0]*(-1 if S_=="L" else 1)>0;rest=1-W[:,ok].sum(1);W[m,F.IX["UpperArm"+S_]]+=rest[m]
        z_=np.ones(W.shape[1],bool);z_[ok]=False;W[:,z_]=0
        if len(f): o.append(dict(p,V=V,f=f,W=W,cut=None))
    write_body(n+"_Arms",P,o)
def one(n):
    means()
    if n.endswith("_Arms"): return arms(n[:-5])
    D=f"{H.ROOT}/Assets/CastUnit/Data"
    if n=="Guard":
        P=Person("Guard");P.dress();P.extras();P.settle();shoulders(P,P.parts);write_body("Guard",P,P.parts,9000,True)
        for g in("Guard0","Guard1","Guard2"): Q=Person(g);h,names=Q.head(g);write_head(f"{D}/Crowd/{g}.wshd.bytes",Q,h,names,lin(Q.w["tone"]),lin(Q.w["hc"]),5200)
        return
    P=Person(n);P.dress();P.extras()
    shoulders(P,P.parts)
    if n in Wd.CAST:
        import look
        write_body(n,P,P.parts);write_body(n+"_Peer",P,P.parts,14000);hv,ht,hc,hn=look.headpart(n,P.r["head"],P.r["hp"]);W=np.zeros((len(hv),len(F.BONES)));W[:,F.IX["Head"]]=1;dark=(hc@np.array([.3,.6,.1]))<.02
        write_body(n+"_Far",P,P.parts+[dict(V=hv,f=np.hstack([ht,ht[:,2:3]]),W=W,col=np.clip(hc,0,1),fab=np.full(len(hv),float(SKIN)),rough=np.where(dark,.95,.6),uv=np.zeros((len(hv),3)),cut=None,name="farhead")],9000)
        keep=[]
        for p in P.parts:       # what a player sees looking down at himself
            if p["name"] in("neck","hands"): continue
            a=sum(p["W"][:,F.IX[b+S_]] for b in("UpperArm","Forearm","ForearmTwist","Hand","Clavicle") for S_ in "LR");ok=(a<.30)&(p["V"][:,1]<1.33*P.s);f=p["f"][ok[p["f"]].all(1)]
            if len(f): keep.append(dict(p,f=f))
        write_body(n+"_Below",P,keep,15000);return
    P.settle();h,names=P.head(n);story=n in STORY;write_body(n,P,P.parts,0 if story else 9000,not story);write_head(f"{D}/{'People' if story else 'Crowd'}/{n}.wshd.bytes",P,h,names,lin(P.w["tone"]),lin(P.w["hc"]),0 if story else 5600)
    if story: write_body(n+"_Far",P,P.parts+asbody(P,h),9000)
if __name__=="__main__":
    a=sys.argv[1:];tx=a[0]=="textures";A=(a[1] if tx else a[0]).replace("\\","/") if a else A;os.environ["MH_ASSETS"]=A
    if tx: textures();sys.exit()
    q=a[1:] or [n for n in WHO]+[n+"_Arms" for n in Wd.CAST]
    if len(q)==1: one(q[0]);sys.exit()
    means();run=[];bad=0
    while q or run:
        while q and len(run)<6: run.append(subprocess.Popen([sys.executable,__file__,A,q.pop(0)]))
        run[0].wait();bad|=run.pop(0).returncode
    sys.exit(bad)
