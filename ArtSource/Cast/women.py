"""Six women of El Marsa: who they are, what they wear, and the cuts the men's wardrobe did not need (skirt, scarf, heels, jewellery).
   python women.py [name ...]   ->  Data/Bodies/<name>.wsbd.bytes, Data/People/<name>.wshd.bytes, Textures/Face_<name>.png"""
import sys,numpy as np,hair as Ha,women_faces as Wf,fit as F,heads as H
from wardrobe import *
from tailor import *
def fem(mus=0.,fat=0.,thin=0.,cup=0.,waist=0.,hips=0.,seat_=0.,hand=-.25):
    return {"universal-female-young-maxmuscle-averageweight":mus,"universal-female-young-averagemuscle-maxweight":fat,"universal-female-young-averagemuscle-minweight":thin,"female-young-averagemuscle-averageweight-maxcup-averagefirmness":max(cup,0),"female-young-averagemuscle-averageweight-mincup-averagefirmness":max(-cup,0),"measure-waist-circ-decr":waist,"hip-scale-horiz-incr":hips,"buttocks-volume-incr":seat_,"l-hand-scale-decr":-hand,"r-hand-scale-decr":-hand,"l-hand-fingers-diameter-decr":.4,"r-hand-fingers-diameter-decr":.4}
FITTED=dict(tent=.55,drop=.75,ease=.010,ease_arm=.011,slack=.02,hang=.9)
BLAZER=([0,.10,.30,.45,.70,1.],[.030,.014,.003,.004,.052,.070]);OPEN=([0,.25,.6,.85,1.],[.020,.030,.045,.056,.062]);VNECK=([0,.60,.72,.88,1.],[.0008,.0008,.012,.036,.046])
SLIM=[.084,.064,.056,.060,.072];PUMP=dict(profile=[.064,.066,.056,.042,.046,.060,.054,.032],sole=.010,pump=1);FLAT=dict(profile=[.064,.066,.056,.042,.048,.062,.056,.034],sole=.012,pump=1)
WOMEN={
# The freight office at night. She has heard what is on the other line and keeps her desk perfectly tidy.
"Dispatcher":dict(s=.925,sw=.81,heel=.030,mix=fem(thin=.10,cup=.15,waist=.7,hips=.25,seat_=.3),
  top=dict(**FITTED,color="#1f4a55",worn="#3c6a72",wear=.25,fabric=COTTON,rough=.84,hem=.900,sleeve=1.90,open=BLAZER,lapel=.006,seed=101,crease=.004),collar=("shirt","#1b424c",COTTON,.84,.050,.020),blouse="#d9cdb4",buttons_one="#b08d4a",
  skirt=dict(color="#23272e",fabric=COTTON,rough=.86,hem=.50,flare=.004,seed=102),stockings=("#3a2a24",.55),shoes=dict(**PUMP,color="#1c1516",fabric=LEATHER,rough=.28,solecolor="#0d0b0b",laces=0,size=.86),
  hair=dict(style="bun",color="#1d120d",n=120,length=.20,seed=11,part=-.022,volume=.007,width=.011),jewel=("pearls","studs","glasses"),watch="gold"),
# Keeps the crew's cars alive. Sleeves rolled, grease on the cheek, never surprised.
"Mechanic":dict(s=.935,sw=.86,heel=0.,mix=fem(mus=.45,cup=-.1,waist=.35,hips=.1,hand=-.05),
  top=dict(color="#3c5470",worn="#7590a8",wear=.55,fabric=DENIM,rough=.9,hem=.985,sleeve=1.28,ease=.015,ease_arm=.015,slack=.03,tent=.7,drop=.35,open=VNECK,lapel=.003,seed=111),collar=("shirt","#37506b",DENIM,.9,.042,.013),roll="#4a6480",buttons="#8d8f90",under=("#b9b4a8",COTTON,"crew",.012),pockets="chest2",
  legs=dict(color="#3c5470",worn="#7d97ad",fade=.7,fabric=DENIM,rough=.9,ease=.012,girth=[.090,.080,.074,.072,.078],slack=.03,seed=115,belt="#4a3120",tucked=1,waist=1.030),shoes=dict(**BOOT,color="#3a2a1e",worn="#7a6248",fabric=LEATHER,rough=.62,solecolor="#12100e",laces=5,size=.90),
  hair=dict(style="tail",color="#14100d",n=110,length=.40,seed=12,volume=.006,width=.010),bandana="#8c2f26",watch="steel"),
# A lead, a deadline and a good coat.
"Reporter":dict(s=.94,sw=.80,heel=.028,mix=fem(thin=.25,cup=.05,waist=.6,hips=.1,seat_=.2),
  top=dict(**{**FITTED,"ease":.013},color="#5b1f22",worn="#9a5548",wear=.45,fabric=LEATHER,rough=.46,hem=.960,sleeve=1.93,open=OPEN,lapel=.008,seed=121,crease=.005),collar=("shirt","#4f1a1d",LEATHER,.44,.052,.022),zip=1,under=("#d2c6ae",KNIT,"roll",.0),
  legs=dict(color="#26344a",worn="#5c7391",fade=.65,fabric=DENIM,rough=.86,ease=.006,girth=[.080,.066,.066,.078,.096],slack=.022,seed=125),shoes=dict(**PUMP,color="#2b1a13",fabric=LEATHER,rough=.35,solecolor="#0f0c0a",laces=0,size=.88),
  hair=dict(style="wave",color="#3a2012",n=260,length=.34,vary=.05,seed=13,part=.026,volume=.014,wave=.006,freq=30,width=.021,flat=.20),jewel=("hoops_s","pendant"),bag=1),
# Up since three for the bread queue. Knows everyone's order and everyone's business.
"Vendor":dict(s=.90,sw=.89,heel=0.,mix=fem(fat=.55,cup=.3,hips=.45,seat_=.4,hand=.0),
  top=dict(color="#3d2f4f",worn="#6d5a7c",wear=.25,fabric=COTTON,rough=.93,hem=.930,sleeve=1.90,ease=.022,ease_arm=.024,slack=.035,tent=.9,drop=.12,seed=131,print="flowers"),collar=None,
  skirt=dict(color="#3d2f4f",fabric=COTTON,rough=.93,hem=.085,flare=.050,seed=132,print="flowers",gown=1,under=1),shoes=dict(**FLAT,color="#5a3b25",fabric=LEATHER,rough=.6,solecolor="#1b1410",laces=0,size=.90),
  scarf=dict(color="#b4683a",print="border"),jewel=("bangles",)),
# Night microbus, day taxi. Denim jacket, sunglasses up, one hand always on the horn.
"Driver":dict(s=.93,sw=.84,heel=0.,mix=fem(cup=.0,waist=.45,hips=.25,seat_=.35),
  top=dict(color="#54708f",worn="#a3b6c6",wear=.6,fabric=DENIM,rough=.86,hem=1.000,sleeve=1.90,ease=.013,ease_arm=.013,slack=.022,tent=.6,drop=.5,rib="#4b6683",open=OPEN,lapel=.006,seed=141),collar=("shirt","#4c6784",DENIM,.86,.046,.016),under=("#d8d3c6",COTTON,"crew",-.018),pockets="chest2",
  legs=dict(color="#1c1f27",worn="#3b4150",fade=.35,fabric=DENIM,rough=.84,ease=.006,girth=[.082,.068,.062,.064,.074],slack=.022,seed=145),shoes=dict(**SNEAK,color="#a9352c",worn="#c9685a",stripe="#ded8ca",fabric=NYLON,rough=.7,solecolor="#d2ccbd",laces=5,lace="#e4dfd2",size=.90),
  hair=dict(style="curl",color="#17100c",n=250,length=.165,clump=.45,seed=14,part=-.030,volume=.026,wave=.009,freq=60,width=.016,flat=.30),jewel=("hoops_l","shades")),
# On her way home from a wedding that was still going when the lights went out.
"Resident":dict(s=.925,sw=.79,heel=.040,mix=fem(thin=.08,cup=.25,waist=1.,hips=.45,seat_=.5),
  top=dict(**{**FITTED,"ease":.004,"tent":.30,"slack":.012},color="#0f4f45",worn="#2f8070",wear=.3,fabric=SATIN,rough=.36,hem=.940,sleeve=.10,neckoff=-.048,seed=151,crease=.003),collar=None,
  skirt=dict(color="#0f4f45",fabric=SATIN,rough=.36,hem=.12,flare=.020,seed=152,gown=1),sash=(1.005,"#0b3a33",SATIN,.3),shoes=dict(**PUMP,color="#b18a45",fabric=LEATHER,rough=.25,solecolor="#1c140c",laces=0,size=.86),
  hair=dict(style="long",color="#1a0f0b",n=270,length=.44,vary=.05,seed=15,part=.030,volume=.016,wave=.008,freq=20,width=.024,flat=.18),jewel=("drops","necklace","bracelet"))}
def variant(a,top=None,legs_=None,face=None,**k):
    """A different person in a related cut: new face mix, build, colours and hair."""
    import copy;d=copy.deepcopy(WOMEN[a]);f=copy.deepcopy(Wf.WHO[a])
    if top: d["top"].update(top)
    if legs_: d["legs"].update(legs_)
    for n,v in k.items():
        if v is None: d.pop(n,None)
        elif isinstance(v,dict) and isinstance(d.get(n),dict): d[n].update(v)
        else: d[n]=v
    f.update(face or {});return d,f
# Passers-by, light meshes. None of them shares a face, a build or an outfit with the six.
STREET={
"Student":variant("Driver",top=dict(color="#7d3b46",worn="#b27a7e",fabric=COTTON,rib="#6b303b",seed=201),legs_=dict(color="#2c3f5c",worn="#6a84a3",fade=.6,seed=202),face=dict(mix={**Wf.base(.2),"head-oval":.6,"nose-scale-horiz-decr":.3,**Wf.LR("eye-scale-incr",.3)},skin="#c08c68",lips="#9a5048",liner=.3,shk=.0,brow="#1b120e"),collar=("shirt","#6f343e",COTTON,.9,.040,.014),s=.915,hair=dict(style="tail",color="#21140e",n=70,length=.34,seed=21,volume=.006,width=.014),jewel=(),shoes=dict(**SNEAK,color="#d8d2c4",worn="#b9b2a2",fabric=NYLON,rough=.7,solecolor="#c8c2b4",laces=0,size=.88)),
"Shopper":variant("Vendor",top=dict(color="#4c5a52",worn="#77857a",seed=211,print=None),face=dict(mix={**Wf.base(.15,.3),"head-oval":.5,"nose-hump-incr":.4,"chin-width-decr":.3},skin="#bd8a66",lips="#8c4b46"),skirt=dict(color="#2c2f33",print=None,seed=212),scarf=dict(color="#cbb89a"),jewel=(),mix=fem(fat=.20,cup=.1,hips=.3,seat_=.2)),
"Nurse":variant("Mechanic",top=dict(color="#c9cec9",worn="#dfe2dc",fabric=COTTON,rough=.9,sleeve=1.05,seed=221,hem=.90),legs_=dict(color="#3d4c5c",worn="#64768a",fabric=COTTON,fade=.1,belt=None,tucked=None,seed=222),face=dict(mix={**Wf.base(.5),"head-round":.35,**Wf.LR("cheek-volume-incr",.25),"mouth-lowerlip-volume-incr":.5},skin="#94633f",lips="#84463f",liner=.45,grease=0),collar=("shirt","#bfc5c0",COTTON,.9,.036,.012),roll=None,under=None,bandana=None,hair=dict(style="bun",color="#120d0a",n=70,length=.20,seed=22,volume=.006,width=.015),watch="steel",shoes=dict(**FLAT,color="#d5d1c6",fabric=LEATHER,rough=.5,solecolor="#a9a598",laces=0,size=.88)),
"Grandmother":variant("Vendor",top=dict(color="#1d1c20",worn="#3a383e",seed=231,print=None),face=dict(mix={**Wf.base(.2,.8),"head-age-incr":.6,"nose-scale-vert-incr":.3},skin="#b3835f",lips="#84544a",liner=.3,line=1.6,age=45),skirt=dict(color="#1d1c20",print=None,seed=232),scarf=dict(color="#2a282d"),jewel=(),s=.875,mix=fem(fat=.35,hips=.3)),
"Clerk":variant("Dispatcher",top=dict(color="#7a5a3a",worn="#a08058",seed=241),face=dict(mix={**Wf.base(.3),"head-diamond":.3,"nose-curve-concave":.3,**Wf.LR("eye-corner2-up",.3),"mouth-upperlip-volume-incr":.4},skin="#aa7550",lips="#a04a3e",line=.1,liner=.6),collar=("shirt","#6c4f33",COTTON,.84,.048,.018),skirt=dict(color="#3a2f28",hem=.44,seed=242),hair=dict(style="wave",color="#20130d",n=130,length=.27,seed=24,part=-.02,volume=.012,wave=.005,freq=30,width=.026,flat=.2),jewel=("studs",),blouse="#e2dcd0",watch=None)}
def torus(B,loop,closed,r,bone,col,rough=.25,fab=METAL,name="jewel",W=None,sides=6):
    """Round wire along a polyline."""
    p=np.asarray(loop,float);n=len(p);t=np.roll(p,-1,0)-np.roll(p,1,0) if closed else np.gradient(p,axis=0);t/=np.linalg.norm(t,axis=1,keepdims=True);ref=p.mean(0);u=p-ref;u-=(u*t).sum(1,keepdims=True)*t;u/=np.maximum(np.linalg.norm(u,axis=1,keepdims=True),1e-9);w=np.cross(t,u);a=np.linspace(0,2*np.pi,sides+1)[:-1];V=(p[:,None]+r*(np.cos(a)[None,:,None]*u[:,None]+np.sin(a)[None,:,None]*w[:,None])).reshape(-1,3);q=np.array([[i*sides+j,((i+1)%n)*sides+j,((i+1)%n)*sides+(j+1)%sides,i*sides+(j+1)%sides] for i in range(n if closed else n-1) for j in range(sides)])
    if (vnorm(V,q)*(V-np.repeat(p,sides,0))).sum()<0: q=q[:,::-1]
    if W is None: W=np.zeros((n,NB));W[:,IX[bone]]=1
    B.add(V,q,np.repeat(W,sides,0),np.array(col) if not isinstance(col,str) else lin(col),fab,rough,name)
def ball(B,c,r,bone,col,rough=.2,fab=METAL,W=None,sx=(1,1,1)):
    a=np.linspace(0,np.pi,6);t=np.linspace(0,2*np.pi,9)[:-1];V=np.array([[np.sin(x)*np.cos(y)*sx[0],np.cos(x)*sx[1],np.sin(x)*np.sin(y)*sx[2]] for x in a for y in t])*r+c;q=np.array([[i*8+j,(i+1)*8+j,(i+1)*8+(j+1)%8,i*8+(j+1)%8] for i in range(5) for j in range(8)])
    if (vnorm(V,q)*(V-c)).sum()<0: q=q[:,::-1]
    X=np.zeros((len(V),NB))
    if W is None: X[:,IX[bone]]=1
    else: X[:]=W
    B.add(V,q,X,lin(col) if isinstance(col,str) else np.array(col),fab,rough,"jewel")
def pattern(kind,p,base,s):
    """Printed cloth, painted into the vertex colours at the density of the mesh."""
    c=np.broadcast_to(base,(len(p),3)).copy()
    if kind=="flowers":
        g=.034*s;a=np.arctan2(p[:,0],p[:,2])*.15*s;k=np.stack([a/g,p[:,1]/g],1);i=np.round(k);r=np.hypot(*(k-i).T);odd=(i.sum(1)%2)==0;m=np.clip((.42-r)/.2,0,1)*odd;tone=np.where((i[:,0]%3==0)[:,None],lin("#c98a3c"),lin("#a8475a"));c+=(tone-c)*m[:,None]*.9
    return c
def skirt(B,o):
    """Everything from the waist down that is not trousers. Hung in Blender, then bound half to the hips and half to the legs."""
    s=B.s;wy=o.get("waist",1.030)*s;wy=min(wy,(B.o["hem"]+.045)*s) if not o.get("gown") or o.get("under") else wy;hy=o["hem"]*s;nu=72;nr=max(12,int((wy-hy)/(.030*s)));ys=np.linspace(wy,hy,nr);A=np.linspace(-np.pi,np.pi,nu+1)[:-1];D=np.stack([np.sin(A),np.cos(A)],1);from scipy.spatial import ConvexHull
    low=(B.T<0)&(np.bincount(B.f.ravel(),minlength=len(B.v))>0);v=B.v[low];c=np.array([0,-.01*s]);R=[]
    for y in ys:
        p=v[abs(v[:,1]-max(y,.14*s))<.02*s][:,[0,2]]-c;k=p[ConvexHull(p).vertices];n=np.roll(k,-1,0)-k;n=np.stack([n[:,1],-n[:,0]],1);n/=np.linalg.norm(n,axis=1,keepdims=True);b=(n*k).sum(1);g=D@n.T;R.append(np.where(g>1e-6,b/np.maximum(g,1e-6),9).min(1))
    R=np.array(R);hip=int(np.argmin(abs(ys-.90*s)))
    for i in range(hip+1,nr):        # falls straight from the hips, legs do not shape it
        if not o.get("pencil"): R[i]=np.maximum(R[i],R[i-1]-.0016*s)
    R=(np.roll(R,1,1)+R+np.roll(R,-1,1))/3;t=np.clip((.93*s-ys)/(.93*s-hy),0,1)[:,None];body=np.stack([D[:,0]*R,np.repeat(ys[:,None],nu,1),D[:,1]*R+c[1]],-1);Q=R+.007*s+o["flare"]*t*(1+.8*np.cos(A*9+1.)*t)+(.006*s*t);V=np.stack([D[:,0]*Q,np.repeat(ys[:,None],nu,1),D[:,1]*Q+c[1]],-1)
    ix=np.arange(nr*nu).reshape(nr,nu);f=np.stack([ix[:-1],ix[1:],np.roll(ix,-1,1)[1:],np.roll(ix,-1,1)[:-1]],-1).reshape(-1,4)
    if o.get("slit"): mid=(ys[:-1]<.52*s)[:,None]&(abs(A-.42)<.05)[None];f=f[~mid.ravel()]
    V=V.reshape(-1,3);body=body.reshape(-1,3)
    if (vnorm(V,f)*V*[1,0,1]).sum()<0: f=f[:,::-1]
    X,f=subdivide(np.hstack([V,body]),f);V,body=X[:,:3],X[:,3:];n=vnorm(V,f);e=((V-body)*n).sum(1);pin=V[:,1]>wy-.03*s
    h,_=simulated(B,"skirt",V,f,body,n,np.maximum(e,.004),pin,lambda:V)
    y=h[:,1]/s;k=step(.965,.80,y);x=step(-.085,.085,h[:,0]/s);sh=step(.60,.44,y)*.85;W=np.zeros((len(h),NB));W[:,IX["Hips"]]=1-k*.92
    for S,w in(("L",1-x),("R",x)): W[:,IX["Thigh"+S]]=k*.92*w*(1-sh);W[:,IX["Shin"+S]]=k*.92*w*sh
    if wy<1.0*s: h=tuck(h,B.top,B.topmesh[1],.004*s,h[:,1]>B.o["hem"]*s-.004)
    else: p=next(q for q in B.parts if q["name"]=="top");p["V"]=tuck(p["V"],Surf(h,f,W),f,.005*s,p["V"][:,1]<wy+.004,.06)
    nn=vnorm(h,f);cv=((smooth(h,f,3)-h)*nn).sum(1);col=pattern(o.get("print"),h,lin(o["color"]),s);col=col*(1+.08*noise(h,9,13))[:,None]*(1-.36*np.clip(cv*420,0,1))[:,None];col*=(1-.25*step(hy+.10*s,hy,h[:,1]))[:,None]
    h2,f2,X2,ri=rim(h,f,W,.004,.03);B.add(h2,f2,X2,np.vstack([col,np.tile(lin(o["color"])*.4,(len(ri),1))]),o["fabric"],o["rough"],"skirt",np.vstack([h,h[:1]*0+h2[len(h):]]));B.parts[-1]["outer"]=len(f);B.sk=Surf(h,f,W)
def sash(B,y,color,fab,rough,h_=.040):
    s=B.s;src=[q for q in B.parts if q["name"] in("top","skirt")];P=np.vstack([q["V"] for q in src]);X=np.vstack([q["W"] for q in src]);a=np.linspace(-np.pi,np.pi,57)[:-1];rows=[]
    for t,r in((-1,-.001),(-.8,.004),(-.3,.0062),(.3,.0056),(.8,.004),(1,-.001)):
        yy=(y+t*h_/2)*s;g=P[abs(P[:,1]-yy)<.012*s];o=[]
        for k in a: d=np.array([np.sin(k),np.cos(k)]);z=g[:,[0,2]]@d;c=z/np.maximum(np.linalg.norm(g[:,[0,2]],axis=1),1e-6);q=z[c>.97];o.append([d[0]*((q.max() if len(q) else .12*s)+r*s),yy,d[1]*((q.max() if len(q) else .1*s)+r*s)])
        rows.append(smooth_poly(np.array(o),True,4))
    V=np.stack(rows,1).reshape(-1,3);f=grid(56,6,True)
    if (vnorm(V,f)*V*[1,0,1]).sum()<0: f=f[:,::-1]
    W=Surf(B.topmesh[0],B.topmesh[1],B.topmesh[2]).at(V)[2];B.add(V,f,W,lin(color)*(1+.15*np.sin(V[:,1]*900+3*V[:,0]))[:,None],fab,rough,"sash")
def legs(B,y0,color,rough=.5,fab=SKIN):
    s=B.s;keep=(B.v[:,1]<y0+.05)&(B.T<0);f,g,n,W,T,L=piece(B,keep,[lambda p,t,l:p[:,1]-y0])
    for S in "LR":       # toes and instep slim down inside the shoe
        R,p0,_=B.G["Foot"+S];q=(g-p0)@R;m=(W[:,IX["Foot"+S]]+W[:,IX["Toe"+S]])>.5;t=step(.02*s,.075*s,q[:,2])*m;q[:,0]*=1-.24*t;low=-.08*s-B.spec.get("heel",0)*0;q[:,1]=q[:,1]*(1-.0*t)-.0*t;g=np.where(m[:,None],q@R.T+p0,g);fl=g[:,1].copy();g[:,1]=np.where(m,np.maximum(fl*(1-.30*t)+.004*t,.004),fl)
    X,f=subdivide(np.hstack([g,W]),f);g,W=X[:,:3],X[:,3:];B.add(g,f,W,np.tile(color,(len(g),1))*(1+.05*noise(g,40,3))[:,None],fab,rough,"legs")
def pumps(B,o):
    """Low heel: the shoe follows the arch, with a separate heel block and an open throat that shows the instep."""
    s=B.s;h=B.spec["heel"];nz,na=17,20;z=np.linspace(0,1,nz);L=.292*s*o["size"]/.9;half=np.interp(z,[0,.06,.2,.42,.68,.85,.95,1],[.014,.029,.034,.034,.048,.043,.024,.004]);arch=h*(1-step(.08,.62,z));top_=np.interp(z,[0,.08,.25,.38,.55,.75,.9,1],o["profile"]);so=o["sole"]
    for S in "LR":
        R,p,_=B.G["Foot"+S];base=np.array([p[0],0,p[2]]);A=np.linspace(0,2*np.pi,na+1)[:-1];q=np.array([[i*na+j,(i+1)*na+j,(i+1)*na+(j+1)%na,i*na+(j+1)%na] for i in range(nz-1) for j in range(na)]);W=np.zeros((nz*na,NB));t=np.repeat(step(.58,.72,z),na);W[:,IX["Foot"+S]]=1-t;W[:,IX["Toe"+S]]=t
        def put(y0,y1,w,col,fab,ro,nm,cap=True):
            V=np.vstack([np.stack([np.sign(np.cos(A))*abs(np.cos(A))**.75*w[k],(y0[k]+y1[k])/2+np.sign(np.sin(A))*abs(np.sin(A))**.7*(y1[k]-y0[k])/2,np.full(na,z[k]*L-.070*s)],1) for k in range(nz)])@R.T+base;f=q;cc=V.reshape(nz,na,3).mean(1).repeat(na,0)
            if (vnorm(V,f)*(V-cc)).sum()<0: f=f[:,::-1]
            ends=[[i0+j,i0+j+1,i0+na-2-j,i0+na-1-j] for i0 in(0,(nz-1)*na) for j in range(na//2-1)];B.add(V,np.vstack([f,ends]),W,col,fab,ro,nm)
        put((arch+so*.5)*1.,(arch+top_*s*.92),half*s,lin(o["color"]),o["fabric"],o["rough"],"shoe");put(arch,arch+so,(half+.003)*s,lin(o["solecolor"]),RUBBER,.7,"sole")
        if h>.005: box(B,np.array([0,h*.5,-.045*s])@R.T+base+[0,0,0],np.array([.036,h+.004,.040])*s,"Foot"+S,lin(o["color"])*.8,o["fabric"],o["rough"],R,"heel")
def scarf(B,o):
    """Cotton headscarf: wraps the skull, closes under the chin and lies on the shoulders."""
    s=B.s;hp=B.r["hp"];V0=B.v;q=B.v-hp;B.v=B.v.copy();ear=(abs(q[:,0])>.066)&(q[:,1]>-.03)&(q[:,1]<.095)&(B.headw>.3);B.v[ear,0]=hp[0]+np.sign(q[ear,0])*(.066+(abs(q[ear,0])-.066)*.12);face=lambda p:.072-np.hypot((p-hp)[:,0]*1.30,((p-hp)[:,1]-.038)*.83)-np.maximum(.030-(p-hp)[:,2],0)*2.5
    keep=(B.v[:,1]>1.30*s)&(B.T<.16)|(B.headw>.5);keep&=np.bincount(B.f.ravel(),minlength=len(B.v))>0;f,g,n,W,T,L=piece(B,keep,[lambda p,t,l:face(p),lambda p,t,l:(1.345-.05*np.maximum(-p[:,2]/s,0)*4)*s-p[:,1]-.10*np.maximum(abs(p[:,0])/s-.05,0)*s*0,lambda p,t,l:t-.10])
    B.v=V0
    # largest piece only: eyes and mouth interior fall away
    import scipy.sparse.csgraph as cg
    e,_,_,_=edges(f);_,lb=cg.connected_components(adj(len(g),e));k=np.bincount(lb).argmax();m=lb==k;f=f[m[f].all(1)];f,(g,W),_=compact(f,g,W);b=np.unique(boundary(f));hole_=np.zeros(len(g),bool);hole_[b]=(g[b,1]>hp[1]-.06)&(g[b,2]>hp[2]+.01)
    body=smooth(g,f,60,.6,hold=hole_);n=vnorm(body,f)
    for _ in range(3): body=body+n*np.maximum(((g-body)*n).sum(1)+.002,0)[:,None];body=smooth(body,f,5,.5,hold=hole_);n=vnorm(body,f)
    n=n+0;n=smooth(n,f,6);n/=np.linalg.norm(n,axis=1,keepdims=True);y=(g[:,1]-hp[1])
    fill=.022*np.exp(-((y+.035)/.045)**2)*s+.010*s;h=body+n*smooth(np.where(hole_,.003,fill),f,4)[:,None];X,f=subdivide(np.hstack([h,body,n,W]),f);h,body,n,W=X[:,:3],X[:,3:6],X[:,6:9],X[:,9:];n/=np.linalg.norm(n,axis=1,keepdims=True)
    y=h[:,1]-hp[1];a=np.arctan2(h[:,0],h[:,2]-hp[2]);z=step(.03,-.03,y);wrap=np.maximum(np.sin((y*1.0+.020*np.cos(a-.5))*330+1.2*np.sin(a*2)),-.5)*.0042*z*step(-.20,-.12,y)+np.maximum(np.sin(a*7+y*55),-.6)*.0022*step(.0,.08,y)*step(.05,-.03,h[:,2]-hp[2]);b=np.unique(boundary(f));pin=np.zeros(len(h),bool);pin[b]=True;h=h+n*(wrap*~pin)[:,None]*s
    pin|=(y>.05);h,_=simulated(B,"scarf",h,f,body,n,np.full(len(h),.012),pin,lambda:h);t=B.top;dd,ii=t.t.query(h);k=((h-t.V[ii])*t.N[ii]).sum(1);o_=(dd<.05)&(k<.006)&(h[:,1]<hp[1]-.07);h[o_]+=t.N[ii[o_]]*(.006-k[o_])[:,None];h=smooth(h,f,2,.4);W=smooth(W,f,10);W/=W.sum(1,keepdims=True);nn=vnorm(h,f);cv=((smooth(h,f,3)-h)*nn).sum(1);col=np.tile(lin(o["color"]),(len(h),1))*(1+.10*noise(h,18,3))[:,None]*(1-.4*np.clip(cv*420,0,1))[:,None]
    from scipy.spatial import cKDTree
    hb=h[b][(h[b][:,1]>hp[1]-.06)&(h[b][:,2]>hp[2]+.01)];d,_=cKDTree(hb).query(h);col+=(lin("#e0c58a")-col)*(np.exp(-((d-.010)/.0022)**2)*.8)[:,None]
    h2,f2,X2,ri=rim(h,f,W,.0035,.012);B.add(h2,f2,X2,np.vstack([col,np.tile(lin(o["color"])*.5,(len(ri),1))]),COTTON,.9,"scarf");B.parts[-1]["outer"]=len(f);B.add(h-nn*.0022,f[:,::-1],W,lin(o["color"])*.55,COTTON,.95,"lining")
def jewels(B,kind,skin_):
    s=B.s;hp=B.r["hp"];gold="#c79a45";t=np.linspace(0,2*np.pi,25)[:-1];v=B.v[np.unique(B.f)];q=v-hp;ear=[q[(q[:,0]*x>.07)&(q[:,1]<.030)&(q[:,1]>-.0)&(abs(q[:,2])<.03)] for x in(-1,1)];lobe=[e[e[:,1].argmin()] if len(e) else np.array([x*.078,.008,.0]) for e,x in zip(ear,(-1,1))]
    for l,x in zip(lobe,(-1,1)):
        c=l+hp+[x*.002,.004,.002]
        if kind in("hoops_s","hoops_l"): r=.011 if kind[-1]=="s" else .021;torus(B,np.stack([0*t+c[0]+x*.003,c[1]-r+np.cos(t)*r,c[2]+np.sin(t)*r],1),True,.0011,"Head",gold)
        if kind=="studs": ball(B,c+[x*.003,-.002,.002],.0042,"Head","#e9e2d2",.18,RUBBER)
        if kind=="drops":
            for i,r in enumerate((.0026,.0034,.0048)): ball(B,c+[x*.003,-.004-.0085*i,.002],r,"Head",gold if i<2 else "#0f6a58",.12,METAL if i<2 else NYLON,sx=(1,1.5,1) if i==2 else (1,1,1))
    def round_neck(y,drop,n=40):
        a=np.linspace(-np.pi,np.pi,n+1)[:-1];from scipy.spatial import cKDTree
        m=(abs(v[:,0])<.13*s)&(v[:,1]>1.36*s)&(v[:,1]<1.56*s);P=v[m];N=B.n[np.unique(B.f)][m];yy=y*s-drop*s*np.clip(np.cos(a),0,1)**2+.018*s*np.clip(-np.cos(a),0,1);o=[]
        for k,y_ in zip(a,yy): g=P[abs(P[:,1]-y_)<.016*s];d=np.array([np.sin(k),np.cos(k)]);h=g[:,[0,2]]-[0,-.01*s];c=h@d/np.maximum(np.linalg.norm(h,axis=1),1e-6);z=h[c>.93]@d;r=np.median(z)+.003 if len(z) else .062*s;o.append([d[0]*r,y_,d[1]*r-.01*s])
        o=np.array(o)
        for _ in range(3): o=(np.roll(o,1,0)+2*o+np.roll(o,-1,0))/4
        return o
    at=lambda p:Surf(B.v,B.f,B.W).at(p)[2]
    if kind in("necklace","pendant","pearls"):
        p=round_neck(1.462 if kind!="pearls" else 1.478,.050 if kind=="necklace" else .060 if kind=="pendant" else .022);W=at(p)
        if kind=="pearls":
            for i in range(0,len(p)): ball(B,p[i],.0036,"Neck","#e9e2d2",.2,RUBBER,W=W[i])
        else:
            torus(B,p,True,.0011 if kind=="pendant" else .0019,None,gold,W=W,sides=5);i=int(p[:,2].argmax());ball(B,p[i]-[0,.008,-.001],.0062 if kind=="necklace" else .005,"Chest","#0f6a58" if kind=="necklace" else gold,.12,NYLON if kind=="necklace" else METAL,W=W[i],sx=(1,1.4,.5))
            if kind=="necklace":
                for d in(-4,-3,-2,-1,1,2,3,4): ball(B,p[(i+d)%len(p)]-[0,.004,-.001],.0030,"Chest",gold,.15,W=W[(i+d)%len(p)])
    if kind in("bangles","bracelet"):
        for S in("LR" if kind=="bangles" else "R"):
            a,c=B.G["Forearm"+S][1],B.G["Hand"+S][1];d=(c-a)/np.linalg.norm(c-a);u=unit(np.cross(d,[0,0,1.]));w=np.cross(d,u);X=np.zeros((24,NB));X[:,IX["ForearmTwist"+S]]=1
            for i in range(4 if kind=="bangles" else 2): r=(.0315 if kind=="bangles" else .027)*s;torus(B,c-d*(.018+.007*i)*s+np.cos(t)[:,None]*u*r+np.sin(t)[:,None]*w*r*.86,True,.0016,None,gold,W=X,sides=5)
    if kind in("glasses","shades"):
        e=hp+np.array([0,.064,.095]);up=0 if kind=="glasses" else .074;bk=.0 if kind=="glasses" else -.030;col="#2a1a14" if kind=="glasses" else "#15110f";tilt=0. if kind=="glasses" else -.75
        def P(l): l=np.asarray(l,float);y=l[:,1]*np.cos(tilt)-l[:,2]*np.sin(tilt);z=l[:,1]*np.sin(tilt)+l[:,2]*np.cos(tilt);return np.stack([l[:,0],y+e[1]+up,z+e[2]+bk],1)
        for x in(-1,1):
            ring=np.stack([x*.032+np.cos(t)*.0245,np.sign(np.sin(t))*abs(np.sin(t))**.8*.0165-.003,.020-.10*abs(np.cos(t)*.0)+0*t-.25*np.maximum(np.cos(t)*x*.0245+.0,0)*.5],1);torus(B,P(ring),True,.0011 if kind=="glasses" else .0016,"Head",col,.3,RUBBER);torus(B,P([[x*.056,.004,.014],[x*.068,.005,-.010],[x*.074,.006,-.055],[x*.075,-.004,-.085]]),False,.0011,"Head",col,.3,RUBBER)
            if kind=="shades": V=P(np.vstack([[[x*.032,-.003,.0195]],ring*[1,1,1]-[0,0,.0005]]));n=len(ring);f=np.array([[0,1+i,1+(i+1)%n,1+(i+1)%n] for i in range(n)]);f=np.vstack([f,f[:,[0,2,1,1]]]);X=np.zeros((len(V),NB));X[:,IX["Head"]]=1;B.add(V,f,X,lin("#1a1512"),NYLON,.08,"lens")
        torus(B,P([[-.0085,.002,.0200],[0,.0045,.0215],[.0085,.002,.0200]]),False,.0011,"Head",col,.3,RUBBER)
def hairdo(B,o,s):
    hp=B.r["hp"];spec=B.face;f=B.f;u=np.unique(f);p=B.v[u]-hp;nrm=B.n[u];sc=Wf.hairline(p);m=(p[:,1]>-.05)&(np.hypot(p[:,0],p[:,2])<.16)&~((abs(p[:,0])>.068)&(p[:,2]>-.030)&(p[:,2]<.030)&(p[:,1]<.083)&(p[:,1]>.0));P,N,sc=p[m]+hp,nrm[m],np.where(p[m][:,1]>-.03,sc[m],0);col=lin(o["color"]);c=hp+[0,.085,-.005]
    cover=[q for q in B.parts if q["name"] in("top","under","collar","neck","shawl")];bv=np.vstack([q["V"] for q in cover]);bn=np.vstack([vnorm(q["V"],q["f"]) for q in cover]);aw=np.concatenate([sum(q["W"][:,IX[b+S]] for b in("UpperArm","Forearm","ForearmTwist","Hand") for S in "LR") for q in cover]);tr_=aw<.35;bv,bn=bv[tr_],bn[tr_];o=dict(o,centre=c);st_=o["style"]
    if st_ in("bun","tail"):
        tie=hp+(np.array([0,.060,-.108]) if st_=="bun" else np.array([0,.105,-.118]));k=dict(o,tie=tie,tail=[0,-.25,-1] if st_=="bun" else [0,-1,-.30],length=.20 if st_=="bun" else .24,vary=.05,wave=.0,rings=11);V,f,U,r,tone=Ha.grow(P,N,sc,None,k);sets=[(V,f,U,r,tone)]
        if st_=="bun": sets.append(Ha.bun(tie+[0,.0,-.020],.036,26,3))
        else:    # the tail itself, hanging free from the tie
            n=34;r_=np.random.RandomState(5);a=r_.rand(n)*6.28;q=np.sqrt(r_.rand(n))*.016;t=np.linspace(0,1,14);X0=tie+np.stack([np.cos(a)*q,np.sin(a)*q,0*a],1);C=X0[:,None]+np.stack([np.cos(a)[:,None]*t*.012*np.sin(t*3),-o["length"]*t[None]**1.1*(.85+.3*r_.rand(n))[:,None]+.02*np.sin(t*3.1),-.030*np.sin(t*2.2)[None]*np.ones((n,1))+np.sin(a)[:,None]*t*.010],-1);C[...,0]+=.006*np.sin(t*9+a[:,None])*t;w=.011*np.ones((n,14))*(1-.85*t[None]**3);V,f,U=Ha.tubes(C,Ha.unit(C-tie+[0,0,.02]),w,w*.45);sets.append((V,f,U,np.repeat(np.tile(t,n),4),np.ones(len(V))));torus(B,tie+np.stack([np.cos(t2:=np.linspace(0,6.28,17)[:-1])*.017,np.sin(t2)*.017,0*t2],1),True,.005,"Head","#8c2f26",.9,KNIT)
    else:
        k=dict(o);k.update(dict(wave=dict(frame=.10,comb=np.array([1.,-.1,-.5])),long=dict(frame=.0,comb=np.array([1.,-.05,-.55])),curl=dict(frame=.15,comb=np.array([1.,.15,-.45])))[st_]);k["rings"]=14 if st_!="curl" else 11;sets=[Ha.grow(P,N,sc,(bv,bn),k)]
    for V,f,U,r,tone in sets:
        y=(V-hp)[:,1];h=step(-.055,.01,y);d=step(-.20,-.09,y);W=np.zeros((len(V),NB));W[:,IX["Head"]]=h;W[:,IX["Neck"]]=(1-h)*d;W[:,IX["Chest"]]=(1-h)*(1-d);c=col*(.55+.60*step(0,.25,r)+.35*step(.5,1.,r))[:,None]*tone[:,None];B.add(V,f,W,c,HAIR,.42,"hair",U)
    # cap under the locks, so no scalp shows through
    f=B.f[((B.v-hp)[B.f][:,:,1]>-.03).all(1)];k=np.zeros(len(B.v));k[u]=np.where(m,Wf.hairline(p),0);f=f[(k[f]>.35).all(1)];f,(V,n),_=compact(f,B.v,B.n);W=np.zeros((len(V),NB));W[:,IX["Head"]]=1;B.add(V+n*.0035,f,W,col*.55,HAIR,.6,"hair",(V-hp)[:,[0,1,2]]*[1,1,.0])
def bagstrap(B):
    """Cross-body strap for the Blender satchel: skinned to the jacket, ends at the two rings of the bag on her right hip."""
    s=B.s;ring=np.array([.232,.905,0.])*s;P=[];t=np.linspace(0,1,34);sh=np.array([-.088,1.452,.0])*s
    for side_ in(1,-1):
        a=ring+[0,0,side_*.157];q=np.stack([np.interp(t,[0,1],[a[0],sh[0]]),np.interp(t,[0,1],[a[1],sh[1]]),side_*(.17*np.sin(np.pi*np.clip(t*.92,0,1))**.6+.0)*s*(1-.0*t)+np.where(t<.25,(.25-t)*0,0)],1);P.append(q if side_==1 else q[::-1])
    p=np.vstack([P[0],P[1][1:]]);e=np.minimum(np.arange(len(p)),np.arange(len(p))[::-1]);o,n,X=B.top.at(p)
    k=step(1,7,e)[:,None];p=p*(1-k)+(o+n*.0065)*k;n=n*k+np.array([1.,0,0])*(1-k)
    for _ in range(6): r=p.copy();r[1:-1]=(p[:-2]+2*p[1:-1]+p[2:])/4;p=r
    o,nn,_=B.top.at(p);d=((p-o)*nn).sum(1);p+=nn*(np.maximum(.0055-d,0)*(e>6))[:,None];n/=np.linalg.norm(n,axis=1,keepdims=True)
    tg=np.gradient(p,axis=0);tg/=np.linalg.norm(tg,axis=1,keepdims=True);w=np.cross(tg,n);w/=np.linalg.norm(w,axis=1,keepdims=True);hw=.0145;pr=[(-hw,0),(-hw,.0018),(-hw+.002,.0030),(hw-.002,.0030),(hw,.0018),(hw,0),(0,-.0006)];V=np.stack([p+w*x+n*y for x,y in pr],1).reshape(-1,3);f=np.array([[i*7+j,(i+1)*7+j,(i+1)*7+(j+1)%7,i*7+(j+1)%7] for i in range(len(p)-1) for j in range(7)])
    if (vnorm(V,f)*(V-np.repeat(p,7,0))).sum()<0: f=f[:,::-1]
    W=X[:,:NB].copy();h=step(8,1,e)[:,None];W=W*(1-h);W[:,IX["Hips"]]+=h[:,0];B.add(V,f,np.repeat(W,7,0),lin("#2f1a0e")*(1+.2*noise(V,70,6))[:,None]*np.tile([1.5,1.3,1,1,1.3,1.5,.6],len(p))[:,None],LEATHER,.5,"strap")
def bandana(B,color):
    hp=B.r["hp"];v=B.v[np.unique(B.f)]-hp;a=np.linspace(-np.pi,np.pi,49)[:-1];rows=[]
    for dy,r in((-.017,.0025),(-.011,.0055),(.0,.0065),(.011,.0055),(.017,.0025)):
        o=[]
        for k in a: y=.100+.016*np.cos(k)+dy;g=v[abs(v[:,1]-y)<.012];d=np.array([np.sin(k),np.cos(k)]);z=g[:,[0,2]]@d;c=z/np.maximum(np.linalg.norm(g[:,[0,2]],axis=1),1e-6);q=z[c>.95];R=(q.max() if len(q) else .09)+r+.004;o.append([d[0]*R,y,d[1]*R])
        rows.append(smooth_poly(np.array(o),True,3)+hp)
    V=np.stack(rows,1).reshape(-1,3);f=grid(48,5,True)
    if (vnorm(V,f)*(V-hp)*[1,0,1]).sum()<0: f=f[:,::-1]
    W=np.zeros((len(V),NB));W[:,IX["Head"]]=1;B.add(V,f,W,lin(color)*(1+.2*noise(V,70,4))[:,None],COTTON,.92,"bandana")
def watch(B,metal):
    S="L";a,c=B.G["Forearm"+S][1],B.G["Hand"+S][1];d=(c-a)/np.linalg.norm(c-a);R=B.G["Hand"+S][0];back=R[:,0]*(1 if S=="L" else -1);back=-back;u=back-(back@d)*d;u/=np.linalg.norm(u);w=np.cross(d,u);t=np.linspace(0,2*np.pi,21)[:-1];s=B.s;X=np.zeros((20,NB));X[:,IX["ForearmTwist"+S]]=1;m="#b9964c" if metal=="gold" else "#9a9ca0"
    for o in(-.006,0,.006): torus(B,c-d*.022*s+d*o+np.cos(t)[:,None]*u*.0285*s+np.sin(t)[:,None]*w*.0245*s,True,.0032,None,m,.3,W=X,sides=5)
    Rm=np.stack([w,u,d],1);box(B,c-d*.022*s+u*.031*s,np.array([.024,.006,.026]),"ForearmTwist"+S,lin(m),METAL,.3,Rm);box(B,c-d*.022*s+u*.0345*s,np.array([.019,.0015,.021]),"ForearmTwist"+S,lin("#e8e2cf"),RUBBER,.15,Rm)
def dress_her(name,dense=1,cut=False):
    w,fc=STREET[name] if name in STREET else (WOMEN[name],Wf.WHO[name]);mix={**fc["mix"],**w["mix"]};sp=dict(w,head="-",id=name,woman=1,mix=mix,skin=fc["skin"],neckcolor=lin(fc["skin"]));sp["legs"]=sp.get("legs") or dict(fabric=COTTON);B=Body(sp);s=B.s
    # relax the same way the face does, so the throat line is identical
    B.face=fc;t=dict(w["top"],dense=dense)
    h,f,W,T=top(B,t)
    if t.get("print"): p=next(q for q in B.parts if q["name"]=="top");n=len(h);k=p["col"][:n]/np.maximum(lin(t["color"]),1e-3);p["col"][:n]=pattern(t["print"],p["V"][:n],lin(t["color"]),s)*np.clip(k,.3,1.6)
    if w.get("zip"): zipper(B,0,0)
    if w.get("collar"): c=w["collar"];collar(B,c[0],c[1],c[2],c[3],*c[4:])
    if w.get("blouse"): undershirt(B,w["blouse"],SATIN,None,-.026)
    if w.get("under"): u=w["under"];undershirt(B,u[0],u[1],"crew" if u[2]=="roll" else None,u[3]+(.030 if u[2]=="roll" else 0))
    if w.get("buttons_one"): patch(B,(.004,1.10),.016,.016,w["buttons_one"],METAL,.3,.007,5,5,shape=lambda u,v,x,y_:(x*np.sqrt(1-v*v*.5),y_*np.sqrt(1-u*u*.5)))
    if "girth" in sp["legs"]: trousers(B,dict(sp["legs"],dense=dense));details(B,sp)
    if w.get("skirt"): skirt(B,w["skirt"])
    if w.get("scarf"): scarf(B,w["scarf"])
    if w.get("sash"): sash(B,*w["sash"])
    if cut: return B
    sk=lin(fc["skin"]);throat(B,sk,t["sleeve"])
    if w.get("skirt"):
        y=(w["skirt"]["hem"]+.07)*s
        if w.get("stockings"): legs(B,y,sk*(1-w["stockings"][1])+lin(w["stockings"][0])*w["stockings"][1],.42,NYLON)
        else: legs(B,y,sk)
    (pumps if w["shoes"].get("pump") else shoes)(B,w["shoes"])
    if w.get("hair"): hairdo(B,w["hair"],s)
    if w.get("bandana"): bandana(B,w["bandana"])
    for j in w.get("jewel",()): jewels(B,j,sk)
    if w.get("watch"): watch(B,w["watch"])
    if w.get("bag"): bagstrap(B)
    return B
def throat(B,sk,cutT):
    """Arms from the sleeve down, and everything between collar and jaw, in the colour and on the surface of the face."""
    s=B.s;v=B.v;hp=B.r["hp"];f,g,n,W,T,L=piece(B,B.T>cutT-.25,[lambda p,t,l:cutT-.07-t]);X,f=subdivide(np.hstack([g,W]),f);g,W=X[:,:3],X[:,3:];col=np.tile(sk,(len(g),1))*(1+.05*noise(g,60,21))[:,None]
    for S in "LR":
        H_,p0,_=B.G["Hand"+S];l=(g-p0)@H_;palm=np.clip((l[:,0]*(1 if S=="L" else -1))/.012,-1,1)*.5+.5
        for nm in("Thumb","Index","Middle","RingPinky","Pinky"):
            b=(nm if nm!="RingPinky" else "Ring")+"3"+S;R,p3,_=B.G[b];q=(g-p3)@R;m=W[:,IX[b]]>.5
            if not m.any(): continue
            tip=q[m][:,1].min();w=step(tip*.35,tip*.5,q[:,1])*m*(1-palm)*(abs(q[:,2])<.0058);col+=(lin(B.face["lips"])*(.9 if B.face["lipk"]>.6 else 0)+sk*[1.15,1.15,1.15]*(0 if B.face["lipk"]>.6 else 1)-col)*(w*.9)[:,None]
    if cutT<1: g=tuck(g,B.top,B.topmesh[1],.0035*s)
    B.add(g,f,W,col,SKIN,.52,"hands")
    line=lambda p:Wf.cutline(p-hp);k=(v[:,1]>1.22*s)&(B.T<.5)&(abs(v[:,0])<.24*s);no=B.spec["top"].get("neckoff",0);bare=no<-.04
    f,g,n,W,T,L=piece(B,k,[lambda p,t,l:line(p)-.004]+([lambda p,t,l:-.105*s-B.neckplane(p),lambda p,t,l:abs(p[:,0])-.105*s] if not bare else [lambda p,t,l:1.27*s-p[:,1],lambda p,t,l:t-.45]));X,f=subdivide(np.hstack([g,W]),f);g,W=X[:,:3],X[:,3:];w=step(-.050,-.006,line(g))[:,None];W=W*(1-w);W[:,IX["Head"]]+=w[:,0];col=np.tile(sk,(len(g),1))*(1+.04*noise(g,55,22))[:,None]
    if hasattr(B,"top"): g=tuck(g,B.top,B.topmesh[1],.003*s)
    if hasattr(B,"under"): g=tuck(g,B.under[0],B.under[1],.003*s)
    g=g-vnorm(g,f)*(.0012*step(-.016,-.008,line(g)))[:,None]
    B.add(g,f,W,col,SKIN,.55,"neck")
def parts(B,face=True):
    r=[(p["V"],F.quads2tris(p["f"]),p["col"],None) for p in B.parts]
    if face: h=Wf.build(B.spec["id"],B.s,1,1024,write=False);r.append((h["V"]+B.r["hp"],h["T"],Wf.colours(h),h["N"]))
    return r
def street(name):
    """Crowd tier: one light body with hair, one light head in vertex colours that still blinks and talks."""
    import build_cast as C,simplify
    w,f=STREET[name];Wf.WHO[name]=f;B=dress_her(name,0)
    for p in B.parts:
        for S in "LR":
            for a,b in(("Thumb2","Thumb"),("Thumb3","Thumb"),("Index2","Index"),("Index3","Index"),("Middle2","Middle"),("Middle3","Middle"),("Ring2","RingPinky"),("Ring3","RingPinky"),("Pinky","RingPinky"),("Pinky2","RingPinky"),("Pinky3","RingPinky")): sharea(p["W"],[a+S],b+S)
    C.write(name,B,target=11000);h=Wf.build(name,w["s"],0,512,write=False);light(h,f"{H.ROOT}/Assets/CastUnit/Data/Crowd/{name}.wshd.bytes",4600)
def light(h,path,n):
    import simplify;c=Wf.colours(h);keep=np.where((h["A"]>1.2)|(np.abs(h["V"][:,1]-.055)<.03)&(h["V"][:,2]>.07)|(np.abs(h["V"][:,1]+.006)<.014)&(h["V"][:,2]>.08),3.,1.);t,i=simplify.pick(h["V"],h["T"],n,keep);Wf.dump(path,h["V"][i],h["N"][i],c[i],h["A"][i],h["UV"][i]*0,t,{k:a[i] for k,a in h["sh"].items()},h["spec"],h["k"],0)
def far(name,B,V,T,C,N=None):
    """Distance version: body, hair and head in one mesh and one material."""
    import build_cast as Cb
    V=np.asarray(V);W=np.zeros((len(V),NB));W[:,IX["Head"]]=1;q=np.hstack([T,T[:,2:3]]);dark=(C@np.array([.3,.6,.1]))<.02;B.add(V,q,W,np.clip(C,0,1),SKIN,np.where(dark,.95,.6),"farhead");Cb.write(name+"_Far",B,drop=("lace","jewel","box","zip","yoke","lens"),target=9000);B.parts.pop()
def export(name):
    import build_cast as C
    if name in STREET: return street(name)
    Wf.build(name,WOMEN[name]["s"],1,1024);B=dress_her(name,1);C.write(name,B,target=64000);h=Wf.build(name,B.s,0,512,write=False);far(name,B,h["V"]+B.r["hp"],h["T"],Wf.colours(h))
if __name__=="__main__":
    import subprocess;a=sys.argv[1:] or list(WOMEN)+list(STREET)
    if len(a)==1: export(a[0])
    else:
        r=[]
        for i in range(0,len(a),6): r+=[p.wait() for p in [subprocess.Popen([sys.executable,__file__,n]) for n in a[i:i+6]]]
        sys.exit(max(r))
