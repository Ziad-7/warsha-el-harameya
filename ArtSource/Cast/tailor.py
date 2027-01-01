"""Cuts and sews one wardrobe onto a fitted body. Everything is procedural and repeatable."""
import numpy as np, fit as F, heads as H
from cloth import *
from fit import IX,BONES,unit
COTTON,DENIM,LEATHER,KNIT,NYLON,SKIN,RUBBER,METAL=range(8)
NB=len(BONES)
def lin(h):
    h=h.lstrip("#");c=np.array([int(h[i:i+2],16) for i in(0,2,4)])/255.;return np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
def step(a,b,x):
    t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def noise(p,f,seed=0):
    r=np.random.RandomState(seed);o=np.zeros(len(p))
    for _ in range(7): k=r.normal(size=3);k*=f*(.6+.8*r.rand())/np.linalg.norm(k);o+=np.sin(p@k+r.rand()*6.28)
    return o/3.5
def calm(v,f,s):
    """Cloth never shows nipples or navel: refit those patches with the smooth surface around them."""
    v=v.copy();mid0=abs(v[:,0])<1e-5;e,_,_,_=edges(f);L=np.linalg.norm(v[e[:,0]]-v[e[:,1]],axis=1);c=np.bincount(e.ravel(),minlength=len(v));m=np.bincount(e.ravel(),np.repeat(L,2),minlength=len(v))/np.maximum(c,1);used=c>0
    fr=used&(v[:,2]>.02*s)
    for lo,hi,x0,x1,R in((1.20,1.36,-.16,-.05,.055),(1.20,1.36,.05,.16,.055),(.98,1.12,-.02,.02,.045)):
        k=np.where(fr&(v[:,1]>lo*s)&(v[:,1]<hi*s)&(v[:,0]>x0*s)&(v[:,0]<x1*s))[0];o=v[k[np.argsort(m[k])[:12]]].mean(0);d=np.hypot(v[:,0]-o[0],v[:,1]-o[1]);ring=fr&(d>R*.85*s)&(d<R*1.5*s);q=lambda p:np.stack([np.ones(len(p)),p[:,0]-o[0],p[:,1]-o[1],(p[:,0]-o[0])**2,(p[:,1]-o[1])**2,(p[:,0]-o[0])*(p[:,1]-o[1])],1)
        near=fr&(d<R*1.3*s)
        for _ in range(3): v=smooth(v,f,25,.6,hold=~(near&(d<R*s)))
        w,*_=np.linalg.lstsq(q(v[ring]),v[ring,2],rcond=None);i=fr&(d<R*1.1*s);v[i,2]+=(q(v[i])@w-v[i,2])*step(R*1.1*s,R*.75*s,d[i])
    v[mid0,0]=0
    return v
class Body:
    def __init__(s,spec):
        n=spec["head"];hb=max(0,H.load(n)["eye"][2]-.100) if n in H.NAMES else 0
        s.hb=hb;s.r=r=F.fit(n,spec["mix"],spec["s"],spec.get("sw",1),spec.get("neck",1),hb);s.s=r["s"];s.f=r["f"];s.v=calm(r["v"],r["f"],r["s"]);s.W=r["W"];s.G=r["G"];s.parts=[];s.spec=spec
        v,W=s.v,s.W;s.n=vnorm(v,s.f);g=lambda *k:sum(W[:,IX[x]] for x in k)
        s.arm={};s.leg={};s.raw={}
        hand=[b for b in BONES if b[:-1].rstrip("23") in("Hand","Thumb","Index","Middle","RingPinky","Ring","Pinky")]
        for S in "LR":
            G=s.G;a,b,c=G["UpperArm"+S][1],G["Forearm"+S][1],G["Hand"+S][1];x=-1 if S=="L" else 1
            hw=g(*[h for h in hand if h[-1]==S]);tu=((v-a)@(b-a))/((b-a)@(b-a));tf=((v-b)@(c-b))/((c-b)@(c-b));side=(v[:,0]*x>0)
            inarm=g("UpperArm"+S,"Forearm"+S,"ForearmTwist"+S)+hw>.5
            t=np.where(tf>-.02,1+np.maximum(tf,0),np.minimum(tu,1));t=np.where(hw>.5,np.maximum(t,2.),t);s.arm[S]=np.where(inarm&side,t,-1);s.raw[S]=np.where(side,np.where(tf>-.02,1+tf,np.minimum(tu,1)),-9)
            a,b,c=G["Thigh"+S][1],G["Shin"+S][1],G["Foot"+S][1];tu=((v-a)@(b-a))/((b-a)@(b-a));tf=((v-b)@(c-b))/((c-b)@(c-b));L=g("Thigh"+S,"Shin"+S)+g("Foot"+S,"Toe"+S)>.5
            t=np.where(tf>0,1+tf,np.minimum(tu,1));s.leg[S]=np.where(L,np.where(g("Foot"+S,"Toe"+S)>.5,np.maximum(t,2.),t),-1)
        s.T=np.maximum(s.arm["L"],s.arm["R"]);s.TR=np.where(s.T>0,np.maximum(s.raw["L"],s.raw["R"]),-1);s.L=np.maximum(s.leg["L"],s.leg["R"]);s.headw=g("Head")
        s.neckplane=lambda p,off=0.:p[:,1]-(s.s*(1.487+spec.get("collar_y",0))+off-(p[:,2]+.02)*.62)
    def axis(s,p,T):
        """Axis point and limb direction for arm parameter T."""
    def cut(s,keep,snap):
        f=s.f[keep[s.f].all(1)];f,(v,n,W,T,L),u=compact(f,s.v,s.n,s.W,s.T,s.L);v=v.copy();b=np.unique(boundary(f));return f,v,n,W,T,L,u,b
    def add(s,V,f,X,col,fab,rough,name,uv=None): s.parts.append(dict(V=V,f=f,W=X,col=np.broadcast_to(col,(len(V),3)).copy(),fab=fab,rough=np.broadcast_to(rough,(len(V),)).copy(),name=name))
def polar(v,c):
    d=v-c;return np.arctan2(d[:,0],d[:,2]),np.hypot(d[:,0],d[:,2])
def snaparm(B,v,T,b,cut):
    for S in "LR":
        G=B.G;a,c=G["Forearm"+S][1],G["Hand"+S][1];d=c-a;x=-1 if S=="L" else 1
        i=b[(T[b]>.9)&(v[b,0]*x>0)];t=1+((v[i]-a)@d)/(d@d);v[i]+=(cut-t)[:,None]*d
    return v
def sharea(W,src,dst,k=1.):
    for a in src: W[:,IX[dst]]+=W[:,IX[a]]*k;W[:,IX[a]]*=1-k
def necked(B,v,off=0.):
    """Inside the neck hole: above the tilted collar plane and close to the neck axis."""
    return (B.neckplane(v,off)>0)&(np.hypot(v[:,0],v[:,2]+.012*B.s)<.098*B.s)|(B.headw>.3)
def evenloop(g,f,sel,it=10):
    """Relax a cut line so it reads as sewn, not as stair steps."""
    for c,cl in chain(boundary(f)):
        if sel(g[c]): g[c]=smooth_poly(g[c],cl,it)
    return g
def hole(B,p,off=0.):
    """Signed neck opening: positive inside (to be cut away)."""
    return np.minimum(B.neckplane(p,off),(.079*B.s-abs(p[:,0]))*.8)
def piece(B,keep,cuts):
    """Select faces, then cut them exactly along each field in `cuts` (functions of position, arm T, raw index data)."""
    f=B.f[keep[B.f].any(1)];f,(v,n,W,T,L,TR),_=compact(f,B.v,B.n,B.W,B.T,B.L,B.TR);X=np.hstack([v,n,W,T[:,None],L[:,None],TR[:,None]])
    for c in cuts: f,X=clip(f,X,c(X[:,:3],X[:,-1],X[:,-2]))
    return f,X[:,:3],X[:,3:6],X[:,6:6+NB],X[:,-3],X[:,-2]
def folds(h,T,L,s,B,amp,seed,arm=True):
    """Directional creases: rings that bunch at elbow, cuff, knee and hem; diagonals that pull from armpit and crotch."""
    d=np.zeros(len(h));r=np.random.RandomState(seed)
    for S in "LR":
        x=-1 if S=="L" else 1;G=B.G
        if arm: P,a,b,c=T,G["UpperArm"+S][1],G["Forearm"+S][1],G["Hand"+S][1]
        else: P,a,b,c=L,G["Thigh"+S][1],G["Shin"+S][1],G["Foot"+S][1]
        m=(P>.12)&(h[:,0]*x>0);t=P[m];ax=np.where((t<1)[:,None],a+(b-a)*t[:,None],b+(c-b)*(t-1)[:,None]);di=unit(c-a);q=h[m]-ax;q-=(q@di)[:,None]*di;u=unit(np.cross(di,[0,0,1.]));w=np.cross(di,u);A=np.arctan2(q@u,q@w)
        ph=r.rand(6)*6.28;wob=.09*np.sin(A+ph[0])+.05*np.sin(2*A+ph[1])+.03*np.sin(3*A+ph[4]);k1,k2=(5.2,8.) if arm else (3.6,6.5)
        inner=.45+.55*np.cos(A-(np.pi if not arm else 0)+.3)
        ring=lambda k,p:np.maximum(np.sin(6.283*k*(t+wob)+p),-.45)
        e=np.exp(-((t-1.)/(.20 if arm else .15))**2)*(.5+.8*np.clip(inner,0,1));g=step(1.35 if arm else 1.55,1.8,t)*(1-.55*step(1.9,2.,t));top_=np.exp(-((t-.25)/.17)**2)*.55
        d[m]=(e*ring(k1,ph[2])+g*ring(k2,ph[3])*.85+top_*np.maximum(np.sin(6.283*(3.1*t+.55*np.sin(A+ph[5]))),-.4))
    if arm:
        d*=step(.10,.38,T);m=T<.12;p=h[m]/s;ph=r.rand(5)*6.28;side=abs(p[:,0]);pull=np.exp(-((p[:,1]-1.27)/.10)**2)*step(.07,.17,side);w=np.exp(-((p[:,1]-1.05)/.06)**2)
        d[m]=pull*np.maximum(np.sin(70*(p[:,1]-side*.9)+ph[0]),-.4)*.8+w*np.maximum(np.sin(62*p[:,1]+4*np.sin(6*p[:,0]+ph[1])+3*p[:,2]),-.4)*.75
    else:
        p=h/s;m=(p[:,1]>.80)&(p[:,1]<.97)&(p[:,2]>0);d[m]+=np.maximum(np.sin(75*(p[m,1]-abs(p[m,0])*.55)),-.3)*np.exp(-((p[m,1]-.88)/.045)**2)*.7
    return d*amp
def top(B,o):
    """Jacket, shirt or hoodie. o: wardrobe options."""
    s=B.s;v=B.v;hem=o["hem"]*s;cutT=o["sleeve"];no=o.get("neckoff",0)
    keep=((B.TR>=0)&(B.TR<cutT+.05)&(B.T>=0)|(B.T<0)&(v[:,1]>hem-.05))&(B.headw<.5)
    f,g,n,W,T,L=piece(B,keep,[lambda p,t,l:np.where(t>.5,-1.,hem-p[:,1]),lambda p,t,l:hole(B,p,no),lambda p,t,l:np.where(t>.5,t-cutT,-1.)])
    b=np.unique(boundary(f));g=evenloop(g,f,lambda p:p[:,1].mean()>1.38*s and abs(p[:,0]).max()<.14*s,4);body=smooth(g,f,10,.5,hold=np.isin(np.arange(len(g)),b))
    n=smooth(n,f,4);n/=np.linalg.norm(n,axis=1,keepdims=True)
    ease=np.where(T>=0,o["ease_arm"]*(1-.35*step(1.55,1.95,T)),o["ease"]);ease=ease*(1-.55*step(1.44*s,1.50*s,g[:,1])*(T<0))
    ease=smooth(ease,f,8);h=g+n*ease[:,None]
    # hang from the chest: the cloth does not follow the waist in
    c=np.array([0,0,-.005*s]);a,r=polar(h,c);tor=T<0;band=tor&(abs(h[:,1]-1.27*s)<.03*s)
    o_=np.argsort(a[band]);aa=a[band][o_];rr=r[band][o_];aa=np.r_[aa-2*np.pi,aa,aa+2*np.pi];rr=np.r_[rr,rr,rr];chest=np.interp(a,aa,rr)
    fall=step(1.27*s,1.05*s,h[:,1]);tgt=chest*(1-(1-o["hang"])*fall);k=np.where(tor&(h[:,1]<1.27*s)&(r<tgt),tgt/np.maximum(r,1e-6),1.);h[:,0]*=k;h[:,2]=c[2]+(h[:,2]-c[2])*k
    if o.get("rib"):   # elastic waist gathers back to the hips
        q=step(hem+.085*s,hem+.05*s,h[:,1])*tor;h[:,0]*=1-.055*q;h[:,2]*=1-.075*q
    if o.get("gather",1)!=1:
        for S in "LR":
            G=B.G;a0,c0=G["Forearm"+S][1],G["Hand"+S][1];x=-1 if S=="L" else 1;m=(T>1.5)&(h[:,0]*x>0);ax=a0+(c0-a0)*(T[m]-1)[:,None];w=step(1.66,1.84,T[m])*(1-o["gather"]);h[m]-=(h[m]-ax)*w[:,None]
    h=smooth(h,f,10,.5,hold=np.isin(np.arange(len(h)),b));dep=((h-body)*n).sum(1);h+=n*np.maximum(ease*.55-dep,0)[:,None]
    # front opening
    op=o.get("open")
    if op:
        mid=np.where((abs(g[:,0])<1e-4)&(g[:,2]>.0)&(T<0))[0];mid=mid[g[mid,1]<1.50*s];isr=h[f][:,:,0].mean(1)>0
        new=np.full(len(h),-1);new[mid]=len(h)+np.arange(len(mid));f=f.copy();m=new[f]>=0;f=np.where(m&isr[:,None],new[f],f)
        ap=lambda q:np.vstack([q,q[mid]]) if q.ndim>1 else np.r_[q,q[mid]]
        h,n,W,body=map(ap,(h,n,W,body));T,ease=ap(T),ap(ease);side=np.sign(h[:,0]);side[mid]=-1;side[len(h)-len(mid):]=1
        y=(h[:,1]-hem)/(1.47*s-hem);w=np.interp(y,op[0],op[1])*s;fr=(h[:,2]>0)&(T<0)
        ax=abs(h[:,0]);h[:,0]+=np.where(fr,side*w*np.exp(-(ax/(.085*s))**2),0);lap=o.get("lapel",0);h[:,2]+=np.where(fr,lap*np.exp(-(ax/(.03*s))**2)*step(.35,.8,y),0)
    sharea(W,["Head"],"Neck");sharea(W,["Neck"],"Chest",.65)
    for S in "LR": sharea(W,["Thigh"+S],"Hips",.75);sharea(W,["Hand"+S],"ForearmTwist"+S,.8)
    X=np.hstack([h,W,T[:,None],ease[:,None],body,n])
    if o.get("dense",1)>0: X,f=subdivide(X,f)
    if o.get("dense",1)>1: X,f=subdivide(X,f)
    h,W,T,ease,body,n=X[:,:3],X[:,3:3+NB],X[:,3+NB],X[:,4+NB],X[:,5+NB:8+NB],X[:,8+NB:11+NB];n=n/np.linalg.norm(n,axis=1,keepdims=True)
    be=np.unique(boundary(f));pin=np.zeros(len(h),bool);pin[be]=True;pin|=(h[:,1]>1.455*s)&(T<.02);tor=T<0
    sl=np.where(T>=0,o["slack"]*(.35+.9*np.exp(-((T-1)/.22)**2)+1.0*step(1.35,1.75,T)),o["slack"]*(.25+.9*step(1.2*s,1.06*s,h[:,1])))
    amp=.0035*o.get("fold",1);ph=noise(h,26,o.get("seed",1));h=h+n*((amp*.5*ph+smooth(folds(h,T,None,s,B,o.get('crease',.0055)*1.7,o.get('seed',1)),f,2))*smooth(np.where(pin,0.,1.),f,6)*~pin)[:,None]
    h0=h.copy();h=drape(h,f,body,n,ease*.5,sl,o.get("it",60),pin=pin,stiff=o.get("stiff",.5));h=h0+(h-h0)*smooth(np.where(pin,0.,1.),f,10)[:,None]*(~pin)[:,None];W=smooth(W,f,6);W/=W.sum(1,keepdims=True)
    Xs=np.hstack([W,T[:,None]])
    nn=vnorm(h,f);cv=((smooth(h,f,3)-h)*nn).sum(1)   # + in creases, - on ridges
    col=np.broadcast_to(lin(o["color"]),(len(h),3)).copy();wear=np.clip(-cv*380,0,1);dark=np.clip(cv*420,0,1)
    col*=(1+.10*noise(h,9,3)+.05*noise(h,40,4))[:,None];col*=(1-.34*dark)[:,None];col+=(lin(o.get("worn",o["color"]))*1.0+.03-col)*(wear*o.get("wear",.35))[:,None]
    rough=np.full(len(h),o["rough"])+.05*noise(h,30,8)
    rb=np.zeros(len(h),bool)
    if o.get("rib"):
        rb=(tor&(h[:,1]<hem+.055*s))|(T>cutT-.20);a,_=polar(h,c);col[rb]=lin(o["rib"])*(1+.06*noise(h[rb],60,9))[:,None];rough[rb]=.95
    # side and armhole seams
    nv=len(h);h2,f2,X2,ri=rim(h,f,Xs,.0045,.03);col=np.vstack([col,np.repeat(np.array([[*(lin(o["color"])*.45)]]),len(ri),0)]);rough=np.r_[rough,np.full(len(ri),.9)]
    fab=np.full(len(h2),float(o["fabric"]));fab[:nv][rb]=KNIT;B.add(h2,f2,X2[:,:NB],col,fab,rough,"top");B.parts[-1]["outer"]=len(f);B.top=Surf(h,f,W);B.topmesh=(h,f,W,T);B.o=o
    return h,f,W,T
def collar(B,kind,color,fabric,rough,h_=.045,spread=.016):
    h,f,W,T=B.topmesh;s=B.s;b=boundary(f);b=b[(T[b]<.02).all(1)&(h[b][:,:,1]>1.40*s).all(1)&(np.hypot(h[b][:,:,0],h[b][:,:,2]+.01).max(1)<.15*s)]
    cs=chain(b);c,closed=max(cs,key=lambda x:len(x[0]));p=h[c]
    if not closed:    # leave out the run down the front edge
        k=(B.neckplane(p,B.o.get("neckoff",0))>-.035*s)|(abs(p[:,0])>.062*s);c=c[k];p=p[k]
    p=smooth_poly(p,closed,6);a=np.arctan2(p[:,0],p[:,2]+.015*s);front=np.exp(-(a/.75)**2);ctr=p.mean(0);out=p-ctr;out[:,1]=0;out/=np.linalg.norm(out,axis=1,keepdims=True);up=np.array([0,1.,0])
    if kind=="shirt":
        fall=(h_+.018*front)*s;pr=[(0,-.002),(.014,-.003),(.027,-.004),(.033,0),(.030,.006)];rows=[p+up*(y*s)+out*(x*s) for y,x in pr]
        for t in(.3,.6,.85,1.): rows.append(p+up*((.030*s-fall*t)[:,None])+out*((.007+spread*t)*s)+np.stack([np.sign(p[:,0])*front*t*.018*s,0*a,front*t*.006*s],1))
        for t in(1.,.6): rows.append(rows[-1 if t==1. else -2]-out*.003*s+up*.001)
    elif kind=="stand":
        pr=[(0,0),(.012,.001),(.026,.003),(.040,.007),(h_+.004,.012),(h_+.006,.016),(h_,.020),(.030,.018),(.012,.014),(-.004,.011)];rows=[p+up*(y*s*(1-.18*front))[:,None]+out*((x+spread*y/.05*.5)*s) for y,x in pr]
    elif kind=="crew":
        pr=[(-.004,.001),(.002,.004),(.010,.0045),(.015,.002),(.015,-.002),(.006,-.004)];rows=[p+up*(y*s)+out*(x*s) for y,x in pr]
    else:   # hood lying on the back
        bk=np.clip(-np.cos(a),0,1)[:,None]**.7;fr=1-bk;rows=[]
        for q in np.linspace(0,1,12):
            th=q*np.pi*1.25;R=(.022+.052*bk)*s;rows.append(p+out*((1-np.cos(th))*R*.62+.002)+up*((np.sin(th)*R*(.9-.1*bk)+q*.004*s-.55*bk*s*.06*q)))
    R=np.stack(rows,1);nu,nv=R.shape[:2]
    if kind=="hood": R+= (noise(R.reshape(-1,3),45,5)*.0028*s).reshape(nu,nv,1)
    fq=grid(nu,nv,closed);V=R.reshape(-1,3);fc=V[fq].mean(1)-ctr
    _,_,Xw=B.top.at(np.repeat(p,nv,0));sgn=np.sign((vnorm(V,fq)[:nv*nu:nv]*out).sum())
    if kind in("shirt","stand","hood","crew") and sgn>0: fq=fq[:,::-1]
    Wc=Xw.copy();q=np.tile(np.linspace(0,1,nv),nu)
    nk=.35 if kind!="crew" else .2;Wc*=1-nk;Wc[:,IX["Neck"]]+=nk
    col=lin(color)*(1+.08*noise(V,30,2))[:,None]*(.78+.22*np.clip(q*2,0,1))[:,None];B.add(V,fq,Wc,col,fabric,rough,"collar")
def smooth_poly(p,closed,it):
    p=p.copy()
    for _ in range(it):
        q=(np.roll(p,1,0)+np.roll(p,-1,0))/2;r=p+.5*(q-p)
        if not closed: r[0],r[-1]=p[0],p[-1]
        p=r
    return p
def patch(B,c,w,h,color,fabric,rough,lift=.0035,nu=7,nv=7,surf=None,rot=0,shape=None,name="patch",z=.3,back=False):
    """Sewn piece: a small padded panel that follows the cloth under it."""
    s=B.s;surf=surf or B.top;u,v=np.meshgrid(np.linspace(-1,1,nu+2),np.linspace(-1,1,nv+2),indexing="ij");e=np.maximum(abs(u),abs(v));uu,vv=np.clip(u*(nu+1)/(nu-1),-1,1),np.clip(v*(nv+1)/(nv-1),-1,1)
    bevel=(e<.999);x,y=uu*w/2*s,vv*h/2*s
    if shape is not None: x,y=shape(uu,vv,x,y)
    cr,sr=np.cos(rot),np.sin(rot);P=np.stack([c[0]*s+x*cr-y*sr,c[1]*s+x*sr+y*cr,np.full_like(x,(-z if back else z)*s)],-1).reshape(-1,3)
    # drop along z onto the cloth
    t=surf.V;from scipy.spatial import cKDTree
    m=(surf.N[:,2]<-.05) if back else (surf.N[:,2]>.05);tr=cKDTree(t[m][:,:2]);d,i=tr.query(P[:,:2],5);wt=1/(d+1e-4)**2;wt/=wt.sum(1,keepdims=True);P[:,2]=(t[m][i][:,:,2]*wt).sum(1)
    n=(surf.N[m][i]*wt[...,None]).sum(1);n/=np.linalg.norm(n,axis=1,keepdims=True);X=(surf.X[m][i]*wt[...,None]).sum(1)
    V=P+n*np.where(bevel.ravel(),lift*s,-.003*s)[:,None];f=grid(nu+2,nv+2)
    if ((np.cross(V[f[:,1]]-V[f[:,0]],V[f[:,2]]-V[f[:,0]])*n[f[:,0]]).sum()<0): f=f[:,::-1]
    ed=np.maximum(abs(uu),abs(vv)).ravel();col=np.broadcast_to(lin(color) if isinstance(color,str) else color,(len(V),3))*(1-.30*(ed>.99)+.06*noise(V,60,7))[:,None]
    B.add(V,f,X[:,:NB],col,fabric,rough,name);return V
def zipper(B,color,x0):
    """Metal teeth along the two front edges."""
    h,f,W,T=B.topmesh;s=B.s;b=boundary(f);b=b[((T[b]<0).all(1))&(h[b][:,:,2].min(1)>0)&(abs(h[b][:,:,0]).max(1)<.12*s)&(h[b][:,:,1].max(1)<1.47*s)]
    for c,cl in chain(b):
        if len(c)<8 or np.ptp(h[c][:,1])<.2: continue
        p=h[c];n=vnorm(h,f)[c];sd=-np.sign(p[:,0].mean());rows=[p+n*.001,p+n*.002+[sd*.004,0,0],p+n*.0005+[sd*.008,0,0],p-n*.004+[sd*.007,0,0]];V=np.stack(rows,1).reshape(-1,3);q=grid(len(c),4)
        if (vnorm(V,q)*np.repeat(n,4,0)).sum()<0: q=q[:,::-1]
        cl=np.tile([[.04]*3,[.13,.115,.09],[.13,.115,.09],[.03]*3],(len(c),1));B.add(V,q,np.repeat(W[c],4,0),cl,METAL,.38,"zip")
def undershirt(B,color,fabric,neck="crew",off=.0):
    s=B.s;v=B.v;keep=(B.T<.12)&(v[:,1]>1.0*s)&(B.headw<.5);f,g,n,W,T,L=piece(B,keep,[lambda p,t,l:hole(B,p,off)+.0])
    fc=g[f].mean(1);ok=(np.hypot(fc[:,0],fc[:,2]+.012*s)<.100*s)&(fc[:,1]>1.42*s)|(fc[:,2]>.02)&(abs(fc[:,0])<.072*s);f,(g,n,W,T),_=compact(f[ok],g,n,W,T)
    g=evenloop(g,f,lambda p:p[:,1].mean()>1.38*s and abs(p[:,0]).max()<.14*s,4);b=np.unique(boundary(f));g=smooth(g+n*.002,f,8,.5,hold=np.isin(np.arange(len(g)),b));sharea(W,["Head"],"Neck");sharea(W,["Neck"],"Chest",.6)
    X,f=subdivide(np.hstack([g,W]),f);g,W=X[:,:3],X[:,3:];col=lin(color)*(1+.08*noise(g,25,11))[:,None];B.add(g,f,W,col,fabric,.86,"under")
    sv=(getattr(B,"top",None),getattr(B,"topmesh",None),getattr(B,"o",None));B.top=Surf(g,f,W);B.topmesh=(g,f,W,np.full(len(g),-1.));B.o=dict(neckoff=off);collar(B,neck,color,KNIT if neck=="crew" else fabric,.9,.036);B.top,B.topmesh,B.o=sv
def trousers(B,o):
    s=B.s;v=B.v;wy=o.get("waist",1.035)*s;hy=.125*s;keep=(v[:,1]<wy+.05)&(B.T<0)&(v[:,1]>hy-.03)
    f,g,n,W,T,L=piece(B,keep,[lambda p,t,l:p[:,1]-wy,lambda p,t,l:hy-p[:,1]]);b=np.unique(boundary(f));body=smooth(g,f,6,.5,hold=np.isin(np.arange(len(g)),b));n=smooth(n,f,5);n/=np.linalg.norm(n,axis=1,keepdims=True)
    e=o["ease"]*(1-.55*step(.93*s,wy,g[:,1]));h=g+n*e[:,None]
    for S in "LR":   # straight 2006 leg: falls from the thigh, does not grip the calf
        G=B.G;a,k,c=G["Thigh"+S][1],G["Shin"+S][1],G["Foot"+S][1];x=-1 if S=="L" else 1;m=(L>.35)&(h[:,0]*x>0);ax=np.where((L<1)[:,None],a+(k-a)*L[:,None],k+(c-k)*(L-1)[:,None]);d=h-ax;r=np.hypot(d[:,0],d[:,2]);t=np.interp(L,[.35,.8,1.,1.5,2.],np.array(o["girth"])*s);q=np.where(m&(r<t),t/np.maximum(r,1e-6),1.);h[:,0]=ax[:,0]+d[:,0]*q if False else np.where(m,ax[:,0]+d[:,0]*q,h[:,0]);h[:,2]=np.where(m,ax[:,2]+d[:,2]*q,h[:,2])
    hm=getattr(B,'o',{}).get('hem',2)*s;h-=n*(.011*s*step(hm-.005*s,hm+.035*s,h[:,1]))[:,None]
    h=smooth(h,f,8,.5,hold=np.isin(np.arange(len(h)),b));h+=n*np.maximum(np.where(h[:,1]>hm,.001,e*.5)-((h-body)*n).sum(1),0)[:,None]
    for S in "LR": sharea(W,["Foot"+S,"Toe"+S],"Shin"+S,.95)
    lo=step(1.5,1.0,L)*0+np.clip((.30*s-h[:,1])/(.30*s-hy),0,1)*(L>1);drop=lo*(hy-o.get('legy',.040)*s);h[:,1]-=drop;body=body.copy();body[:,1]-=drop
    X=np.hstack([h,W,L[:,None],e[:,None],body,n])
    if o.get("dense",1)>0: X,f=subdivide(X,f)
    if o.get("dense",1)>1: X,f=subdivide(X,f)
    h,W,L,e,body,n=X[:,:3],X[:,3:3+NB],X[:,3+NB],X[:,4+NB],X[:,5+NB:8+NB],X[:,8+NB:11+NB];n=n/np.linalg.norm(n,axis=1,keepdims=True);be=np.unique(boundary(f));pin=np.zeros(len(h),bool);pin[be]=True;pin|=h[:,1]>.99*s
    sl=o["slack"]*(.15+.8*np.exp(-((L-1.)/.16)**2)+1.3*step(1.5,1.9,L)+.5*np.exp(-((h[:,1]/s-.86)/.05)**2));h=h+n*((.0015*noise(h,24,o.get("seed",5))+folds(h,np.full(len(h),-1.),L,s,B,o.get("crease",.0065)*1.5,o.get("seed",5),False))*~pin)[:,None]
    h=drape(h,f,body,n,np.where(h[:,1]>hm,.0005,e*.5),sl,o.get("it",60),pin=pin,stiff=.5);W=smooth(W,f,5);W/=W.sum(1,keepdims=True);nn=vnorm(h,f);cv=((smooth(h,f,3)-h)*nn).sum(1)
    col=np.broadcast_to(lin(o["color"]),(len(h),3))*(1+.10*noise(h,8,13)+.05*noise(h,45,14))[:,None];col=col*(1-.36*np.clip(cv*420,0,1))[:,None]
    fade=(np.exp(-((L-.45)/.35)**2)*.55+np.exp(-((L-1.)/.12)**2)*.6)*np.clip(nn[:,2],0,1)*o.get("fade",0)+np.clip(-cv*380,0,1)*.35;col+=(lin(o.get("worn",o["color"]))-col)*np.clip(fade,0,.9)[:,None];col*=(1-.35*step(1.8,2.,L))[:,None]
    x=h[:,0];seam=np.zeros(len(h))
    for S in "LR":
        G=B.G;ax=G["Thigh"+S][1]+(G["Foot"+S][1]-G["Thigh"+S][1])*np.clip((G["Thigh"+S][1][1]-h[:,1])/(G["Thigh"+S][1][1]-G["Foot"+S][1][1]),0,1)[:,None];sg=-1 if S=="L" else 1;m=x*sg>.0;seam=np.maximum(seam,m*np.exp(-((h[:,2]-ax[:,2]+.005)/.004)**2)*.35)
    col*=(1-seam)[:,None];h2,f2,X2,ri=rim(h,f,W,.004,.03);col=np.vstack([col,np.tile(lin(o["color"])*.4,(len(ri),1))]);B.add(h2,f2,X2,col,o["fabric"],np.r_[np.full(len(h),o["rough"]),np.full(len(ri),.9)],"trousers");B.parts[-1]["outer"]=len(f);B.tr=Surf(h,f,W)
    if o.get("belt"):
        yb=np.linspace(wy-.040*s,wy-.004*s,5);A=np.linspace(-np.pi,np.pi,49)[:-1];hb=h[(h[:,1]>wy-.05*s)];a,r=polar(hb,np.array([0,0,0]));od=np.argsort(a);rr=np.interp(A,np.r_[a[od]-2*np.pi,a[od],a[od]+2*np.pi],np.tile(r[od],3));rr=(np.roll(rr,1)+rr+np.roll(rr,-1))/3
        pr=[-.001,.005,.006,.005,-.001];V=np.stack([np.stack([np.sin(A)*(rr+p*s),np.full(48,y),np.cos(A)*(rr+p*s)],1) for y,p in zip(yb,pr)],1).reshape(-1,3);q=grid(48,5,True);q=q[(np.cos(A[q[:,0]//5])>.80)];nr=V*[1,0,1]
        if (vnorm(V,q)*nr).sum()<0: q=q[:,::-1]
        _,_,X_=B.tr.at(V);B.add(V,q,X_[:,:NB],lin(o["belt"])*(1+.2*noise(V,60,3))[:,None],LEATHER,.48,"belt")
        z=rr[24]+.009*s
        for (x0,y0,w,hh) in((0,.018,.046,.005),(0,-.018,.046,.005),(-.022,0,.005,.040),(.022,0,.005,.040),(0,0,.003,.034)): box(B,np.array([x0*s,wy-.022*s+y0*s,z]),np.array([w,hh,.005])*s,"Hips",(.40,.37,.31),METAL,.35)
    return h
def box(B,c,d,bone,col,fab,rough,Rm=None,name="box"):
    i=np.array([[x,y,z] for x in(-1,1) for y in(-1,1) for z in(-1,1)],float)*d/2;i=i@(Rm.T if Rm is not None else np.eye(3))+c;q=[[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]];V=np.vstack([i[a] for a in q]);f=np.arange(24).reshape(6,4);nn=vnorm(V,f);f[((nn[f[:,0]]*(V[f].mean(1)-c)).sum(1)<0)]=f[((nn[f[:,0]]*(V[f].mean(1)-c)).sum(1)<0)][:,::-1]
    W=np.zeros((24,NB));W[:,IX[bone]]=1;B.add(V,f,W,np.array(col),fab,rough,name)
def skin(B,cutT,color,handcol=None):
    """Hands (and bare forearms), plus throat and nape trimmed to sit inside the scan."""
    s=B.s;v=B.v;f,g,n,W,T,L=piece(B,B.T>cutT-.25,[lambda p,t,l:cutT-.07-t]);c=np.array(color)
    col=np.tile(c,(len(g),1))*(1+.06*noise(g,60,21))[:,None]
    for S in "LR":
        H_,p,_=B.G["Hand"+S];l=(g-p)@H_;palm=np.clip((l[:,0]*(1 if S=="L" else -1))/.012,-1,1)*.5+.5;m=(T>=1.98)&(g[:,0]*(-1 if S=="L" else 1)>0)
        col[m]*=np.stack([1+.10*palm[m],1+.12*palm[m],1+.13*palm[m]],1)
        for nm in("Thumb","Index","Middle","RingPinky","Pinky"):   # knuckles and nails
            for k in("","2","3"):
                b=(nm if not(nm=="RingPinky" and k) else "Ring")+k+S;d=np.linalg.norm(g-B.G[b][1],axis=1);w=np.exp(-(d/.009)**2)*(1-palm);col*=1-np.stack([.10*w,.20*w,.20*w],1)
            b=(nm if nm!="RingPinky" else "Ring")+"3"+S;R,p3,_=B.G[b];q=(g-p3)@R;tipy=q[(W[:,IX[b]]>.6)][:,1].min();w=step(tipy*.45,tipy*.6,-q[:,1]*-1 if False else q[:,1])*(W[:,IX[b]]>.5)*(1-palm)*(abs(q[:,2])<.006);col+=(c*[1.18,1.28,1.3]-col)*(w*.7)[:,None]
    B.add(g,f,W,col,SKIN,.56,"hands")
    h=B.r["head"];hp=B.r["hp"];chin=h["chin"]+hp[1] if h is not None else 1.56*s
    line=lambda p:p[:,1]-(chin+.016-np.clip((p[:,2]-hp[2]-.075),-.125,.05)*.62);k=(v[:,1]>1.36*s)&(B.T<0)&(line(v)<.05)&(abs(v[:,0])<.16*s)
    f,g,n,W,T,L=piece(B,k,[lambda p,t,l:line(p),lambda p,t,l:-.10*s-B.neckplane(p),lambda p,t,l:np.where(p[:,2]>0,abs(p[:,0])-.085*s,np.hypot(p[:,0],p[:,2]+.012*s)-.100*s)]);X,f=subdivide(np.hstack([g,W]),f);g,W=X[:,:3],X[:,3:];nc=np.array(B.spec.get("neckcolor",color));col=np.tile(nc,(len(g),1))*(1+.05*noise(g,45,22))[:,None]
    if h is not None:     # tuck the upper edge inside the scan and continue its own skin or beard colour
        import look
        from scipy.spatial import cKDTree
        hv,ht,hc,hn=look.headpart(B.spec["head"],h,hp);u=np.unique(ht);hv,hc,hn=hv[u],hc[u],hn[u];t=cKDTree(hv);d,j=t.query(g);dep=((g-hv[j])*hn[j]).sum(1);w=step(.020,.004,d);push=np.clip(dep+.006,0,.016)*w;g=g-hn[j]*push[:,None]
        d,j=t.query(g,12);cc=np.median(hc[j],1);cw=step(.030,.006,d[:,0])*.9;col=col*(1-cw)[:,None]+cc*cw[:,None]
    if B.spec.get("beard"): bw=step(-.062,-.020,line(g))*step(hp[2]-.015,hp[2]+.025,g[:,2])*B.spec["beard"][1];col=col*(1-bw)[:,None]+lin(B.spec["beard"][0])*bw[:,None]
    if h is not None:
        # Follow the scan's own front surface from just behind, so neither daylight nor a shelf shows under the chin.
        fr=(hn[:,2]>.15)&(hv[:,2]>hp[2]+.02)&(hv[:,1]<chin+.06);t2=cKDTree(hv[fr][:,:2]);yy=np.maximum(g[:,1],chin+.010);d2,j2=t2.query(np.stack([g[:,0],yy],1),10);front=np.median(hv[fr][j2][:,:,2],1)-.014-np.maximum(chin+.010-g[:,1],0)*.55
        up_=step(-.085,-.045,line(g))*(d2[:,0]<.02)*(g[:,2]>hp[2]+.015);g[:,2]+=(np.minimum(g[:,2],front)-g[:,2])*up_;rise=step(-.045,-.010,line(g))*up_*step(.030,.012,front-g[:,2])*step(chin+.030,chin+.016,g[:,1]);g[:,2]+=(front-g[:,2])*rise
        bk=(hn[:,2]<-.15)&(hv[:,2]<hp[2]-.01);t3=cKDTree(hv[bk][:,:2]);d3,j3=t3.query(g[:,:2],8);rear=np.median(hv[bk][j3][:,:,2],1)+.008;m=(g[:,2]<hp[2]-.02)&(d3[:,0]<.02)&(line(g)>-.06);g[m,2]=np.maximum(g[m,2],rear[m])
    w=step(-.070,-.022,line(g))[:,None];W=W*(1-w);W[:,IX["Head"]]+=w[:,0]
    g=smooth(g,f,3,.4);col=smooth(col,f,4);col*=(1-.25*step(-.05,0,line(g))*(g[:,2]>hp[2]-.02))[:,None];B.add(g,f,W,col,SKIN,.6,"neck")
def shoes(B,o):
    """Lasted shoe: sole outline, vamp, toe box, heel counter, collar, laces."""
    s=B.s;nz,na=19,20;z=np.linspace(0,1,nz);L=.300*s*o.get("size",1)
    half=np.interp(z,[0,.06,.2,.42,.68,.85,.95,1],[.013,.031,.037,.039,.053,.047,.029,.005]);inner=np.interp(z,[0,.3,.55,.8,1],[0,-.004,.0,.006,.010])
    topy=np.interp(z,[0,.08,.25,.38,.55,.75,.9,1],o["profile"]);so=o["sole"];lift=np.interp(z,[0,.35,.6,1],[0,0,0,o.get("spring",.012)])
    for S in "LR":
        R,p,_=B.G["Foot"+S];x=-1 if S=="L" else 1;base=np.array([p[0],0,p[2]]);A=np.linspace(0,2*np.pi,na+1)[:-1]
        def ring(k,w,y0,y1,sq): c,sn=np.cos(A),np.sin(A);e=2/sq;return np.stack([np.sign(c)*abs(c)**e*w-inner[k]*x,(y0+y1)/2+np.sign(sn)*abs(sn)**e*(y1-y0)/2,np.full(na,(z[k]*L)-.072*s)],1)
        W=np.zeros((nz*na,NB));t=np.repeat(step(.60,.74,z),na);W[:,IX["Foot"+S]]=1-t;W[:,IX["Toe"+S]]=t;q=grid(nz,na+0,False)
        q=np.array([[i*na+j,(i+1)*na+j,(i+1)*na+(j+1)%na,i*na+(j+1)%na] for i in range(nz-1) for j in range(na)])
        def put(V,col,fab,ro,nm):
            V=V@R.T+base;f=q
            cc=V.reshape(nz,na,3).mean(1).repeat(na,0)
            if (vnorm(V,f)*(V-cc)).sum()<0: f=f[:,::-1]
            ends=[]
            for i0 in(0,(nz-1)*na): ends+=[[i0+j,i0+j+1,i0+na-2-j,i0+na-1-j] for j in range(na//2-1)]
            B.add(V,np.vstack([f,np.array(ends)]),W,col,fab,ro,nm)
        up=np.vstack([ring(k,half[k]*s*.97,(so*.6+lift[k])*s,(topy[k]+lift[k])*s,2.5) for k in range(nz)])
        yy=(up[:,1]/s);c=lin(o["color"])*(1+.18*noise(up,45,31))[:,None];zz=np.repeat(z,na);c*=(1-.35*np.exp(-((zz-.74)/.012)**2)*(yy>so+.01)-.25*np.exp(-((zz-.30)/.010)**2))[:,None]
        if o.get("stripe"): m=(abs(zz-.5-(yy-.05)*.9)<.035)&(yy>.03)&(yy<.085);c[m]=lin(o["stripe"])
        c=c+(lin(o.get("worn",o["color"]))-c)*(step(.86,.97,zz)*.6)[:,None];put(up,c,o["fabric"],o["rough"],"shoe")
        sl=np.vstack([ring(k,(half[k]+.0045)*s,(lift[k]*1.0)*s,(so+lift[k]+(.010*(z[k]<.3) if o.get("heel") else 0))*s,7) for k in range(nz)]);put(sl,np.tile(lin(o["solecolor"]),(nz*na,1))*(1-.35*(sl[:,1]<.006))[:,None],RUBBER,.82,"sole")
        for i in range(o.get("laces",4)):
            zc=.40+i*.055;y=np.interp(zc,z,topy)*s+.0015*s;V0=np.array([0,y,zc*L-.072*s])@R.T+base;box(B,V0,np.array([.040-.003*i,.004,.006])*s,"Foot"+S,lin(o.get("lace","#1a1714")),KNIT,.9,R,"lace")
