"""Faces of the six women. Anatomy and expression shapes: MakeHuman CC0. Every face is mixed by hand here, painted in texture space and
written in the game's WSHD v2 head format with a 1024 face map. No photograph and no real person was used.
Head space: metres, origin at the Head joint, eyes at (0,.064,.095), +Z forward, her left = -X."""
import numpy as np,struct,os,mhbase as mh,fit as F,heads as H,bake
from cloth import *
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter
def lin(h):
    h=h.lstrip("#");c=np.array([int(h[i:i+2],16) for i in(0,2,4)])/255.;return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def noise(p,f,seed=0,n=7):
    r=np.random.RandomState(seed);o=np.zeros(len(p))
    for _ in range(n): k=r.normal(size=3);k*=f*(.6+.8*r.rand())/np.linalg.norm(k);o+=np.sin(p@k+r.rand()*6.28)
    return o/(n*.5)
LR=lambda a,w:{f"l-{a}":w,f"r-{a}":w}
def base(afr=.25,old=0.): return {"caucasian-female-young":1-afr-old,"african-female-young":afr,"caucasian-female-old":old}
WHO={
"Dispatcher":dict(age=39,mix={**base(.15,.18),"head-oval":.5,"nose-hump-incr":.45,"nose-scale-vert-incr":.3,"nose-point-width-decr":.5,**LR("cheek-bones-incr",.35),**LR("eye-corner2-up",.35),"chin-width-decr":.3,"mouth-scale-horiz-incr":.25,"mouth-lowerlip-volume-incr":.5,**LR("eye-scale-incr",.25)},
  skin="#c6946f",lips="#9a3f3c",lipk=.75,liner=.9,shadow="#6d5148",shk=.45,blush=.5,brow="#1c120d",browk=.95,arch=.0042,browt=.0027,iris="#3a2013",line=.45),
"Mechanic":dict(age=29,mix={**base(.45),"head-square":.25,"nose-width3-decr":.4,"nose-point-up":.3,**LR("cheek-volume-decr",.3),"chin-width-incr":.2,"mouth-upperlip-volume-incr":.5,"mouth-lowerlip-volume-incr":.5,**LR("eye-height2-incr",.35)},
  skin="#a9744c",lips="#95524a",lipk=.35,liner=.25,shadow="#7a5240",shk=.1,blush=.25,brow="#140e0b",browk=1.,arch=.0026,browt=.0034,iris="#2c170c",line=0.,grease=1),
"Reporter":dict(age=33,mix={**base(.1),"head-diamond":.45,"nose-curve-convex":.35,"nose-scale-horiz-decr":.5,**LR("cheek-bones-incr",.55),"chin-prominent-incr":.25,"chin-height-incr":.2,"mouth-cupidsbow-incr":.5,"mouth-lowerlip-volume-incr":.35,**LR("eye-corner2-down",.25),**LR("eye-scale-incr",.35)},
  skin="#d2a37e",lips="#8d2f35",lipk=.9,liner=.7,shadow="#58464a",shk=.35,blush=.4,brow="#2a1a11",browk=.85,arch=.0030,browt=.0026,iris="#5a3a1a",line=.1,mole=(-.022,-.004)),
"Vendor":dict(age=45,mix={**base(.35,.38),"head-round":.55,"head-fat-incr":.45,"nose-volume-incr":.35,"nose-scale-horiz-incr":.25,**LR("cheek-volume-incr",.5),"chin-height-decr":.2,"mouth-scale-horiz-incr":.35},
  skin="#a06b45",lips="#8a4a42",lipk=.3,liner=.8,shadow="#5a3c30",shk=.15,blush=.3,brow="#1a1310",browk=.9,arch=.0020,browt=.0029,iris="#23120a",line=.8),
"Driver":dict(age=31,mix={**base(.6),"head-invertedtriangular":.3,"nose-width2-decr":.3,"chin-triangle":.35,**LR("cheek-bones-incr",.3),"mouth-upperlip-volume-incr":.75,"mouth-lowerlip-volume-incr":.75,**LR("eye-corner2-up",.55)},
  skin="#8e5f3f",lips="#7c3f3c",lipk=.5,liner=.6,shadow="#4b3a33",shk=.25,blush=.3,brow="#100b09",browk=1.,arch=.0048,browt=.0027,iris="#1d0f08",line=0.),
"Resident":dict(age=27,mix={**base(.25),"head-oval":.6,"nose-scale-vert-decr":.25,"nose-curve-concave":.3,"nose-point-width-decr":.5,"nose-nostrils-width-decr":.4,**LR("cheek-bones-incr",.45),"chin-width-decr":.45,"mouth-upperlip-volume-incr":.6,"mouth-lowerlip-volume-incr":.8,"mouth-cupidsbow-incr":.4,**LR("eye-scale-incr",.5),**LR("eye-corner2-up",.4)},
  skin="#c99670",lips="#a3262e",lipk=1.,liner=1.,shadow="#4a5a4c",shk=.75,blush=.6,brow="#1a100c",browk=1.,arch=.0050,browt=.0025,iris="#4a3a16",line=0.)}
GAZE={"LookLeft":(-25,"y"),"LookRight":(25,"y"),"LookUp":(-18,"x"),"LookDown":(18,"x")}      # eyeballs turn in their sockets
SHAPES={"JawOpen":{"mouth-open":.50},"MouthWide":{"mouth-corner-puller":.45,"mouth-retraction":.35},"MouthPucker":{"mouth-pursing":.70},"MouthFrown":{"mouth-depression":.60},
 "BrowUp":{"eyebrows-left-up":1.,"eyebrows-right-up":1.},"BrowFurrow":{"eyebrows-left-down":.9,"eyebrows-right-down":.9},"BlinkL":{"eye-left-closure":1.},"BlinkR":{"eye-right-closure":1.},
 "Squint":{"eye-left-slit":.55,"eye-right-slit":.55},"Shout":{"mouth-open":.85,"mouth-retraction":.3},"LipPress":{"mouth-compression":.55},"Smile":{"mouth-corner-puller":.85,"eye-left-slit":.25,"eye-right-slit":.25}}
def hairline(p):
    x,y,z=p.T;ax=abs(x);w=.0016*noise(p,420,3);top=.121-.50*np.maximum(ax-.026,0);front=st(top-.003,top+.005,y+w)
    side=st(-.004,.004,(.024+(y-.045)*.66)-z+w)*st(.036,.050,y)          # temple: runs from above the ear up to the forehead corner
    nape=st(-.028,-.050,z)*st(-.045,-.022,y);behind=st(.012,.0,z)*st(.000,.030,y);return np.clip(np.maximum(np.maximum(front*(y>.05),side),np.maximum(nape,behind)),0,1)
def geometry(spec,s):
    """Base level: skin, and the separate small parts (eyes, lashes, teeth, tongue), all with expression deltas."""
    v,vt,f,fuv,g,names=F.base();v=mh.morph(v,spec["mix"]);u=mh.to_unity(v);B=mh.skeleton(v);P={k:mh.to_unity(a[0]) for k,a in B.items()};me=(P["eye.L"]+P["eye.R"])/2;k=s*1.01;o=np.array([0,.064,.095]);L=lambda q:(q-me)*k+o;p=L(u)
    D={}
    for n,m in SHAPES.items():
        d=np.zeros_like(v)
        for t,w in m.items(): i,q=mh.target(t);d[i]+=q*w
        D[n]=mh.to_unity(d)*k
    p=p+D["Squint"]*spec.get("lid",.85)+D["Smile"]*spec.get("warm",.30)+D["LipPress"]*.22    # relaxed lids and a hint of a smile at rest
    lip=np.zeros((len(v),3))
    for j,(t,w) in enumerate((("mouth-upperlip-volume-incr",3.0),("mouth-lowerlip-volume-incr",4.0))): i,q=mh.target(t);lip[i,j+1]=np.linalg.norm(q,axis=1)*100/w
    lip[:,0]=lip[:,1:].max(1)
    G=lambda *n:np.vstack([f[g==names.index(x)] for x in n])[:,::-1]
    return p,f[g==0][:,::-1],D,lip,{x:L(P["eye."+x]) for x in "LR"},G,k
def cutline(p): return p[:,1]-(-.052-np.clip(p[:,2]-.075,-.19,.05)*.62)
def eye(c,r,iris):
    """Eyeball with a real iris: rings sit on the pupil, iris and limbus edges, and a slightly raised cornea."""
    a=np.r_[0,.09,.155,.18,.27,.36,.425,.455,.51,.75,1.,1.3,1.6];nu=24;th=np.linspace(0,2*np.pi,nu+1)[:-1];V=[];C=[];ic=lin(iris);rs=np.random.RandomState(4)
    for q in a:
        bump=1+.045*np.exp(-(q/.34)**4);z=np.cos(q);x=np.sin(q);V.append(np.stack([np.cos(th)*x,np.sin(th)*x,np.full(nu,z)],1)*r*bump)
        if q<=.155: col=np.tile([.004,.004,.004],(nu,1))
        elif q<=.425: col=ic*(.55+1.5*st(.2,.42,q))*(1+.35*rs.rand(nu)[:,None])*(1-.45*st(.2,1.,np.sin(th)))[:,None]
        elif q<=.455: col=np.tile(ic*.25,(nu,1))
        else: col=np.tile([.56,.50,.45],(nu,1))*(1-.25*st(.75,1.2,q))*(1-.42*st(.0,.9,np.sin(th)*q))[:,None]*[1,1-.10*st(.6,1.2,q),1-.12*st(.6,1.2,q)]
        C.append(col)
    V=np.vstack(V)+c;q=grid(len(a),nu);q=np.array([[i*nu+j,(i+1)*nu+j,(i+1)*nu+(j+1)%nu,i*nu+(j+1)%nu] for i in range(len(a)-1) for j in range(nu)])
    if (vnorm(V,q)*(V-c)).sum()<0: q=q[:,::-1]
    return V,q,np.vstack(C)
def lashes(p,D,quads,upper,n,ln):
    """Separate tapered lashes instead of a solid card: rooted on the lid, riding on every expression."""
    u=np.unique(quads);t=cKDTree(p[u]);x=p[u];side=np.sign(x[:,0].mean());order=np.argsort(x[:,0]*side);z=x[:,2];c=np.array([x[:,0].mean(),x[:,1].mean(),z.min()-.006])
    dist=np.linalg.norm(x-c,axis=1);a=np.arctan2(x[:,1]-c[1],(x[:,0]-c[0])*side);A=np.linspace(np.quantile(a,.03),np.quantile(a,.97),n);R=[];T=[];idx=[]
    for q in A:
        w=np.where(abs(a-q)<.22)[0]
        if len(w)<2: continue
        i=w[dist[w].argmin()];j=w[dist[w].argmax()];R.append(x[i]);T.append(x[j]);idx.append(u[i])
    R,T,idx=map(np.array,(R,T,idx));d=T-R;d/=np.maximum(np.linalg.norm(d,axis=1,keepdims=True),1e-9);out=np.clip((R[:,0]-c[0])*side/.014,-1,1);d[:,0]+=side*.35*out;d[:,1]+=.45 if upper else -.35;d/=np.linalg.norm(d,axis=1,keepdims=True);l=ln*(.7+.5*np.clip(out,0,1))*(.85+.3*np.random.RandomState(3).rand(len(R)))
    wv=np.array([.00042 if upper else .00022,0,0]);V=np.stack([R-wv,R+wv,R+d*(l*.6)[:,None]+[0,(.0010 if upper else -.0004),0]+wv*.6,R+d*l[:,None]+[0,(.0028 if upper else -.0008),0]],1).reshape(-1,3);k=np.arange(len(R))*4;f=np.vstack([np.stack([k,k+1,k+2,k+3],1),np.stack([k+1,k,k+3,k+2],1)]);return V,f,np.repeat(idx,4)
def texture(spec,S,P,lip,m,rim,Ey):
    """Painted face. P: position of every texel, lip: lip mask, rim: lid edge points per eye."""
    q=P[m];x,y,z=q.T;ax=abs(x);sk=lin(spec["skin"]);hair=lin(spec["brow"]);c=np.tile(sk,(len(q),1));seed=abs(hash(spec["skin"]))%97 if False else int(spec["skin"][1:3],16)
    c*=(1+.045*noise(q,55,seed)+.03*noise(q,170,seed+1)+.022*noise(q,900,seed+2)+.018*noise(q,2300,seed+3))[:,None]
    red=np.exp(-((ax-.040)/.019)**2-((y-.028)/.017)**2)*(z>.03)*(.45+spec["blush"])+.55*np.exp(-(x/.013)**2-((y-.020)/.014)**2)*(z>.09)+.5*st(.072,.082,ax)*(z<.03);c*=1-np.stack([.0*red,.17*red,.16*red],1)
    warm=np.exp(-((y-.11)/.03)**2)*(z>.05);c*=1+np.stack([.03*warm,.03*warm,.0*warm],1)
    up_,lo_=lip[:,1],lip[:,2];lip=lip[:,0];seam=(abs(up_-lo_)<.22)&(up_+lo_>.35)&(ax<.014)&(z>.07);my=np.median(y[seam]) if seam.sum()>20 else -.006
    lw=st(.16,.42,lip)*(z>.06);edge=np.exp(-((lip-.28)/.09)**2)*(z>.06);lc=lin(spec["lips"]);lc2=lc*(1+.22*noise(q*[1,.12,1],1500,5))[:,None]*(1.15-.35*np.exp(-((y-my)/.0016)**2))[:,None];k=spec["lipk"];c+=(sk*[.80,.52,.50]*(1-k)+lc2*k-c)*(lw*.92)[:,None];c*=(1-.16*edge*(1-lw))[:,None]
    co=np.exp(-((y-my-.0006-.9*np.maximum(ax-.018,0)*spec.get('warm',.30))/.0021)**2)*st(.010,.016,ax)*st(.0285,.0235,ax)*(z>.055);c+=(lc*.34-c)*(.0*co)[:,None]
    for S_ in "LR":
        e=Ey[S_];sd=np.sign(e[0]);dx=(x-e[0])*sd;dy=y-e[1];near=(x*sd>0)&(z>.045);d,_=cKDTree(rim[S_]).query(q);up=dy>-.0005
        crease=np.exp(-((dy-.0085+.14*np.maximum(abs(dx)-.008,0))/.0030)**2)*st(.022,.010,abs(dx));lid=st(.0125,.004,d)*st(.0,.003,dy)*near;c+=(lin(spec["shadow"])-c)*np.clip(lid*spec["shk"]+crease*near*.30,0,.9)[:,None]
        ln_=np.where(up,st(.0021+.0011*np.clip(dx/.012,0,1),.0006,d),st(.0011,.0003,d)*.55)*near;wing=np.exp(-((dy-.0015-.32*(dx-.014))/.0009)**2)*st(.012,.015,dx)*st(.022,.016,dx)*near*(spec["liner"]>.65);c+=(np.array([.006,.005,.005])-c)*np.clip(ln_*(.35+.65*spec["liner"])+wing*spec["liner"],0,.97)[:,None]
        under=np.exp(-((dy+.0115)/.0035)**2)*st(.020,.006,abs(dx-.002))*near;c*=1-np.stack([.10*under,.15*under,.10*under],1)*(1+spec["line"])
        t=(dx+.0165)/.040;yb=.0205+spec["arch"]*np.sin(np.clip(t*.95,0,1)*np.pi*.95)+.0016*t-.006*np.maximum(t-.72,0)**1.1*2.2;th=spec["browt"]*(1-.62*st(.45,1.,t))*(.72+.28*st(0,.15,t));b=abs(dy-yb)/th;mask=st(1.25,.55,b)*st(-.03,.05,t)*st(1.02,.90,t)*near
        ang=1.15-1.0*st(0,.45,t);st_=.35+.65*np.sin((dx*np.cos(ang+1.57)+dy*np.sin(ang+1.57))*7600+2.2*noise(q,500,9));c+=(hair*1.1-c)*np.clip(mask*(.74+.36*st_)*spec["browk"],0,.97)[:,None]
    if spec["line"]:   # age: laugh lines, lid bags
        nl=np.exp(-((ax-.0235-.40*(.022-y))/.0016)**2)*st(-.010,.000,y)*st(.026,.018,y)*(z>.06);cf=np.exp(-((y-.060-.25*(ax-.052))/.0011)**2)*st(.047,.051,ax)*st(.064,.056,ax)*(z>.03);c*=(1-(.24*nl+.16*cf)*spec["line"])[:,None]
    if spec.get("mole"): mx,my_=spec["mole"];c+=(np.array([.05,.022,.014])-c)*(np.exp(-(((x-mx)**2+(y-my_)**2)/.0011**2)**2)*(z>.05))[:,None]
    if spec.get("grease"): g=np.exp(-((ax-.046)/.016)**2-((y-.018)/.006)**2)*(x>0)*st(-.1,.5,noise(q*[1,2.6,1],260,8))*.55+np.exp(-((x+.018)/.014)**2-((y-.104)/.004)**2)*.4*(z>.05);c+=(np.array([.035,.03,.028])-c)*np.clip(g,0,.7)[:,None]
    sc=hairline(q)*(1-((ax>.066)&(z>-.032)&(z<.030)&(y>.005)&(y<.083)));fuzz=st(-.016,.0,hairl(q))*.0;c+=(hair*.9-c)*np.clip(sc*.97+fuzz,0,1)[:,None]
    img=np.zeros((S,S,3));img[m]=np.clip(c,0,1);return bake.pad(img,m)
def hairl(q): return q[:,1]*0-1
def unwrap(p):
    a=np.arctan2(p[:,0],p[:,2]+.0);return np.stack([.5+.5*np.sign(a)*(abs(a)/np.pi)**.78,.03+.96*(p[:,1]+.13)/.35],1)
def build(name,s,level=1,size=1024,write=True):
    spec=WHO[name];p,skinf,D,lip,Ey,G,k=geometry(spec,s);keep=(cutline(p)>-.030)&(np.hypot(p[:,0],p[:,2])<.17)&(p[:,1]>-.14);bf=skinf[keep[skinf].all(1)];names=list(D)
    X=np.hstack([p,lip]+[D[n] for n in names]);f,(X,),_=compact(bf,X);f,X=clip(f,X,-.008-cutline(X[:,:3]))
    for _ in range(level): X,f=subdivide(X,f)
    V,lp=X[:,:3],X[:,3:6];N=vnorm(V,f);uv=unwrap(V)
    # split the seam at the back of the head
    f=f.copy();span=np.ptp(uv[f][:,:,0],axis=1)>.5;add={};n0=len(V)
    for r in np.where(span)[0]:
        for c in range(4):
            i=f[r,c]
            if uv[i,0]<.5: f[r,c]=add.setdefault(i,n0+len(add))
    if add: i=np.array(list(add));V,N,X,lp=(np.concatenate([a,a[i]]) for a in(V,N,X,lp));uv=np.vstack([uv,uv[i]+[1,0]])
    T=F.quads2tris(f);col=np.ones((len(V),3));al=np.where((abs(V[:,0])>.070)&(V[:,2]<.030)&(V[:,2]>-.032)&(V[:,1]>.005)&(V[:,1]<.085),.55,0.)
    rim={}
    for S_ in "LR": q=np.unique(G(f"helper-{S_.lower()}-eyelashes-1",f"helper-{S_.lower()}-eyelashes-2"));a=p[q];c=Ey[S_];d=np.linalg.norm(a-c,axis=1);b=np.unique(boundary(bf));b=b[np.linalg.norm(p[b]-c,axis=1)<.019*k/.95];rim[S_]=p[b] if len(b)>6 else a[d<np.median(d)]
    W=np.array([1.,1.]);(Pm,Lm),m=bake.maps(uv,T,[V,lp],size,np.hypot(V[:,0],V[:,2]));img=texture(spec,size,Pm,Lm[m],m,rim,Ey);img[:int(size*.02)]=1.
    parts=[(V,N,col,al,uv,T,{n:X[:,6+3*i:9+3*i] for i,n in enumerate(names)})]
    def small(V,q,c,alpha,own=None,follow=None):
        n=vnorm(V,q);t=F.quads2tris(q);t=t[np.linalg.norm(np.cross(V[t[:,1]]-V[t[:,0]],V[t[:,2]]-V[t[:,0]]),axis=1)>1e-12];z=np.zeros((len(V),3));parts.append((V,n,np.broadcast_to(c,(len(V),3)),np.full(len(V),alpha),np.full((len(V),2),.008),t,{x:(D[x][follow] if follow is not None else z) for x in names}))
    for S_ in "LR":
        h=np.unique(G(f"helper-{S_.lower()}-eye"));r=np.median(np.linalg.norm(p[h]-Ey[S_],axis=1));V_,q,c=eye(Ey[S_],r*.985,spec["iris"]);small(V_,q,c,2.);e_=V_-Ey[S_]
        for n,(a_,ax_) in GAZE.items(): a_=np.radians(a_);c_,s_=np.cos(a_),np.sin(a_);M=np.array([[c_,0,s_],[0,1,0],[-s_,0,c_]]) if ax_=="y" else np.array([[1,0,0],[0,c_,-s_],[0,s_,c_]]);parts[-1][6][n]=e_@M.T-e_
        for i,n,ln in((1,48,.0078),(2,30,.0040)):
            q=G(f"helper-{S_.lower()}-eyelashes-{i}");upper=p[np.unique(q)][:,1].mean()>Ey[S_][1]-.001;V_,q,fo=lashes(p,D,q,upper,n if upper else 26,(.0078 if upper else .0026)*(.75+.35*spec["liner"]));small(V_,q,[.006,.005,.005],0.,follow=fo)
    for n,c in(("helper-upper-teeth",[.55,.50,.42]),("helper-lower-teeth",[.50,.45,.38]),("helper-tongue",[.30,.10,.09])): q=G(n);q,(V_,ix),_=compact(q,p,np.arange(len(p)));small(V_-[0,0,.0025],q,np.array(c)*.8,0.,follow=ix)
    o=0;cat=[[],[],[],[],[],[]];names=names+list(GAZE);sh={n:[] for n in names}
    for a in parts:
        for i in range(5): cat[i].append(a[i])
        cat[5].append(a[5]+o);o+=len(a[0])
        for n in names: sh[n].append(a[6].get(n,np.zeros((len(a[0]),3))))
    V,N,C,A,UV,T=(np.concatenate(a) for a in cat);sh={n:np.vstack(a) for n,a in sh.items()}
    import build_cast;ao=build_cast.occlusion(V,N,T,48);C=C*(.45+.55*np.clip(ao*1.25,0,1))[:,None]
    if write:
        from PIL import Image
        Image.fromarray((np.where(img<=.0031308,img*12.92,1.055*np.clip(img,1e-6,1)**(1/2.4)-.055)*255+.5).clip(0,255).astype("u1")[::-1]).save(f"{H.ROOT}/Assets/CastUnit/Textures/Face_{name}.png")
        dump(f"{H.ROOT}/Assets/CastUnit/Data/People/{name}.wshd.bytes",V,N,C,A,UV,T,sh,spec,k,1)
    return dict(V=V,N=N,C=C,A=A,UV=UV,T=T,sh=sh,img=img,spec=spec,k=k,nskin=len(parts[0][0]))
def dump(path,V,N,C,A,UV,T,sh,spec,k,uvflag):
    """WSHD v3: as v2, but every expression stores only the vertices it moves (count, indices, 0.01 mm deltas)."""
    o=bytearray(b"WSHD")+struct.pack("<5i",3,len(V),T.size,len(sh),uvflag)+struct.pack("<12f",0,.064,.095,.031*k,-.05,.2,*lin(spec["skin"]),*lin(spec["brow"]));o+=np.hstack([V,N,np.clip(C,0,1),A[:,None],UV]).astype("<f4").tobytes()+T.astype("<i4").tobytes()
    for n,a in sh.items(): q=np.round(a*1e5).astype("<i2");i=np.where(np.abs(q).max(1)>0)[0];o+=struct.pack("<B",len(n))+n.encode()+struct.pack("<i",len(i))+i.astype("<i4").tobytes()+q[i].tobytes()
    os.makedirs(os.path.dirname(path),exist_ok=True);open(path,"wb").write(o)
def colours(h):
    im=h["img"];S=im.shape[0];return im[np.clip((h["UV"][:,1]*S).astype(int),0,S-1),(h["UV"][:,0]*S).astype(int)%S]*h["C"]
