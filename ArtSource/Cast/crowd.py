"""Street people: the same anatomy and tailor, lighter meshes, 29-bone rig, faces written in the game's own WSHD v2 head format."""
import struct,numpy as np,mhbase as mh,fit as F,heads as H,wardrobe as Wd
from tailor import *
from civilians import CIV
FACE={ # morphs, hair colour, hair length mm, hairline lift, brow, moustache, stubble, grey cap
"MillWorker":({"african-male-young":.25,"head-oval":.5},"#16110e",9,.0,1,1,.25),
"MarketVendor":({"african-male-young":.35,"head-fat-incr":.8,"nose-volume-incr":.5},"#1b1512",7,.020,1,1,.45),
"Commuter":({"african-male-young":.1,"head-triangular":.5,"nose-hump-incr":.5},"#1d1611",14,.0,.9,0,.12),
"MicrobusDriver":({"african-male-young":.2,"head-square":.7,"head-fat-incr":.35,"nose-scale-horiz-incr":.5},"#120e0c",8,.012,1,1,.35),
"DockLoader":({"african-male-young":.55,"head-square":.5},"#0f0c0a",4,.004,1,0,.40),
"ElderResident":({"caucasian-male-old":1.,"african-male-young":.15,"nose-hump-incr":.8},"#8f8c86",6,.030,.8,1,.10),
"StudentM":({"african-male-young":.2,"head-oval":.7,"nose-scale-horiz-incr":.2},"#18110d",18,-.004,.95,0,.10),"Baker":({"african-male-young":.3,"head-round":.5,"head-fat-incr":.5},"#17120f",6,.014,1,1,.30),"Fisherman":({"caucasian-male-old":.45,"african-male-young":.5,"head-rectangular":.4,"nose-hump-incr":.5},"#3d3833",7,.020,1,1,.50),
"Guard0":({"african-male-young":.3,"head-square":.5},"#14100d",5,.0,1,1,.18),"Guard1":({"african-male-young":.45,"head-oval":.6},"#14100d",5,.0,1,1,.25),"Guard2":({"african-male-young":.1,"head-triangular":.5,"nose-hump-incr":.6},"#1a1411",6,.0,1,0,.12)}
def face(name,skin,s,hb=0.):
    mix,hair,mm,lift,brow,mou,stub=FACE[name];guard=name.startswith("Guard");m=dict(mix);m.setdefault("caucasian-male-young",max(0,1-sum(w for k,w in m.items() if "male" in k)))
    v,vt,f,fuv,g,names=F.base();v=mh.morph(v,m);u=mh.to_unity(v);B=mh.skeleton(v);W=mh.weights(len(v));P={k:mh.to_unity(x[0]) for k,x in B.items()};Q={k:mh.to_unity(x[1]) for k,x in B.items()}
    me=(P["eye.L"]+P["eye.R"])/2;k=s*1.01;u=(u-me)*k+[0,.064,.095];L=lambda q:(q-me)*k+np.array([0,.064,.095])
    bf=f[g==0][:,::-1];eyes=np.vstack([f[g==names.index("helper-l-eye")],f[g==names.index("helper-r-eye")]])[:,::-1]
    line=lambda p:p[:,1]-(-.052-np.clip(p[:,2]-.075,-.19,.05)*.62)
    keep=(line(u)>-.012)&(np.hypot(u[:,0],u[:,2])<.16)&(u[:,1]>-.08);bf=bf[keep[bf].all(1)];al=np.vstack([bf,eyes]);ne=len(bf);fq,(p,),idx=compact(al,u);isE=np.zeros(len(p),bool);isE[np.unique(fq[ne:])]=True
    def w(n):
        a=np.zeros(len(u))
        if n in W: a[W[n][:,0].astype(int)]=W[n][:,1]
        return a[idx]
    n=vnorm(p,fq);x,y,z=p.T;ax=abs(x);c=np.tile(lin(skin),(len(p),1));c*=(1+.05*noise(p,70,9))[:,None]
    red=np.exp(-((ax-.036)/.017)**2-((y-.030)/.017)**2)*(z>.05)+.8*np.exp(-(x/.014)**2-((y-.018)/.016)**2)*(z>.09);c*=1-np.stack([.02*red,.16*red,.18*red],1)
    lips=np.zeros(len(p))
    for a in W:
        if "oris" in a: lips=np.maximum(lips,w(a))
    mouth=p[lips>.6];my=mouth[:,1].mean() if len(mouth) else -.008;ly=np.exp(-((y-my)/.0068)**2-(ax/.023)**4)*(z>.075);c=c*(1-ly)[:,None]+(lin(skin)*[.78,.52,.50])*ly[:,None]
    sock=np.exp(-((ax-.031)/.017)**2-((y-.064)/.012)**2)*(z>.05);c*=(1-.30*sock)[:,None]
    hc=lin(hair)*(1+.5*noise(p,260,4))[:,None]
    br=np.exp(-((y-.0835-.16*(ax-.030)*(ax<.043)+.35*np.maximum(ax-.043,0))/.0042)**2)*step(.012,.019,ax)*step(.056,.048,ax)*(z>.05)*brow;c=c*(1-.85*br)[:,None]+hc*(.85*br)[:,None]
    hl=.123+lift-.55*np.maximum(ax-.030,0);front=(z>.01);scalp=np.where(front,step(hl-.004,hl+.005,y),np.where(y>.030,step(.020,.0,z),step(-.030,-.045,z)*step(-.030,-.010,y)));scalp=np.maximum(scalp,step(.006,-.010,z)*step(.030,.050,y))
    ear=(ax>.072)&(z>-.032)&(z<.032)&(y>.005)&(y<.085);scalp=np.where(ear,0,scalp);side=step(.060,.030,y)
    off=scalp*mm/1000.*(1-.6*side)*(1+.35*noise(p,120,6)+.25*noise(p,300,7));off=np.where(isE,0,off)
    bd=step(.020,.0,y)*(z>.0)*step(-.075,-.055,y)*(1-ly)*stub*(1-np.exp(-((y-.0)/.012)**2-(ax/.05)**2)*.3);c=c*(1-bd)[:,None]+(lin(skin)*.25+hc*.35)*bd[:,None]
    if mou: mt=np.exp(-((y-my-.0125)/.0052)**2)*step(.034,.024,ax)*(z>.07);off+=mt*.0035;c=c*(1-mt*.92)[:,None]+hc*(mt*.92)[:,None]
    c=c*(1-scalp)[:,None]+hc*scalp[:,None]
    if guard:     # beret sits on the scalp
        cap=step(.118,.126,y+.10*(z<0)*0);off=np.where(cap>.5,.011+.006*np.sin(np.arctan2(x,z)+.8),off);c=c*(1-cap)[:,None]+lin("#1b2634")*cap[:,None]
    for S in ".L",".R":
        ec=L(P["eye"+S]);d=p-ec;r=np.linalg.norm(d[isE],axis=1);m_=isE&(x*ec[0]>0);d=p[m_]-ec;q=np.hypot(d[:,0],d[:,1]);col=np.tile([.50,.46,.42],(m_.sum(),1));col[(q<.0062)&(d[:,2]>0)]=[.045,.022,.012];col[(q<.0028)&(d[:,2]>0)]=[.004,.004,.004];c[m_]=col
    p2=p+n*off[:,None];shapes={};Z=lambda:np.zeros_like(p)
    jaw=w("jaw")
    for a in W:
        if a!="jaw" and ("oris04" in a or "oris03" in a or "oris05" in a or a in("tongue00","tongue01")) : pass
    low=np.clip(w("jaw")+sum(w(a) for a in W if a.startswith(("oris04","oris03","oris06","oris07"))),0,1);piv=np.array([0,.020,.005]);th=np.radians(15);d=p2-piv;R=np.stack([d[:,0],d[:,1]*np.cos(th)-d[:,2]*np.sin(th),d[:,2]*np.cos(th)+d[:,1]*np.sin(th)],1);jo=(R-d)*low[:,None];shapes["JawOpen"]=jo;shapes["Shout"]=jo*1.25
    mw=np.exp(-((y-my)/.018)**2)*(z>.05);sx=np.sign(x);a=Z();a[:,0]=sx*.0055*mw*np.clip(ax/.02,0,1);a[:,1]=.002*mw*np.clip(ax/.02,0,1);shapes["MouthWide"]=a;a=Z();a[:,0]=-x*.28*mw;a[:,2]=.004*mw*(ax<.02);shapes["MouthPucker"]=a;a=Z();a[:,1]=-.0045*mw*np.exp(-((ax-.022)/.010)**2);shapes["MouthFrown"]=a
    bz=np.exp(-((y-.086)/.013)**2)*(z>.04)*(ax<.055);a=Z();a[:,1]=.0055*bz;shapes["BrowUp"]=a;a=Z();a[:,1]=-.0042*bz*np.exp(-((ax-.016)/.014)**2);a[:,0]=-sx*.0025*bz;shapes["BrowFurrow"]=a
    sq=Z()
    for S,k_ in((".L","BlinkL"),(".R","BlinkR")):
        ec=L(P["eye"+S]);a=Z();d=p2-ec;m_=(~isE)&(x*ec[0]>0)&(d[:,2]>0);t=np.exp(-((d[:,0])/.015)**2);up=m_&(d[:,1]>0)&(d[:,1]<.011);lo=m_&(d[:,1]<=0)&(d[:,1]>-.008);a[up,1]=-(d[up,1]+.0022)*t[up];a[up,2]=.0012*t[up];a[lo,1]=.0010*t[lo];shapes[k_]=a;sq+=a*.35
    shapes["Squint"]=sq;a=Z();a[:,1]=(my-y)*mw*.25*(ax<.03);a[:,2]=-.0015*mw*(ax<.03);shapes["LipPress"]=a
    N=vnorm(p2,fq);t=F.quads2tris(fq);t=t[np.linalg.norm(np.cross(p2[t[:,1]]-p2[t[:,0]],p2[t[:,2]]-p2[t[:,0]]),axis=1)>1e-11];earm=np.where((ax>.078)&ear,.7,0.)
    import simplify;t,sel=simplify.pick(p2,t,4600,np.where(isE|(ly>.3)|(sock>.35),3.,1.));p2,N,c,earm=p2[sel],N[sel],c[sel],earm[sel];shapes={k_:a[sel] for k_,a in shapes.items()}
    o=bytearray(b"WSHD")+struct.pack("<5i",2,len(p2),t.size,len(shapes),0)+struct.pack("<12f",0,.064,.095,.031*k,-.05,.2,*lin(skin),*lin(hair))
    o+=np.hstack([p2,N,np.clip(c,0,1),earm[:,None],np.zeros((len(p2),2))]).astype("<f4").tobytes()+t.astype("<i4").tobytes()
    for k_,a in shapes.items(): o+=struct.pack("<B",len(k_))+k_.encode()+a.astype("<f4").tobytes()
    open(f"{H.ROOT}/Assets/CastUnit/Data/Crowd/{name}.wshd.bytes","wb").write(o);return p2,t,np.clip(c,0,1)
def build(n,write,only=False,cut=False):
    import os;os.makedirs(f"{H.ROOT}/Assets/CastUnit/Data/Crowd",exist_ok=True);sp=dict(CIV[n],id=n)
    if n!="Guard": sp["sw"]=1.
    B=Wd.dress(n,0,sp)
    if cut: return
    if sp.get("vest"): vest(B,*sp["vest"])
    if sp.get("guard"): uniform(B)
    for p in B.parts:      # fold finger joints and keep the twist bone: crowd rig stays light
        W=p["W"]
        for S in "LR":
            for a,b in(("Thumb2","Thumb"),("Thumb3","Thumb"),("Index2","Index"),("Index3","Index"),("Middle2","Middle"),("Middle3","Middle"),("Ring2","RingPinky"),("Ring3","RingPinky"),("Pinky","RingPinky"),("Pinky2","RingPinky"),("Pinky3","RingPinky")): sharea(W,[a+S],b+S)
    H_=[face(n,sp["skin"],sp["s"])] if n!="Guard" else [face(f"Guard{i}",k,sp["s"]) for i,k in enumerate((sp["skin"],"#96663f","#b9835d"))]
    if not only: write(n,B)
    return B,H_
def vest(B,color,hem):
    h,f,W,T=B.topmesh;s=B.s;n=vnorm(h,f);ap=lambda p:np.where(p[:,2]>0,(.030+.042*step(1.15*s,1.42*s,p[:,1]))*s-abs(p[:,0]),-.05);X=np.hstack([h,n,W,T[:,None]])
    q,X=clip(f,X,X[:,-1]-.16);q,X=clip(q,X,ap(X[:,:3]));q,X=clip(q,X,(hem+.02)*s-X[:,1]);v=X[:,:3]+X[:,3:6]*.006*s;w=X[:,6:6+NB];c=lin(color)*(1+.10*noise(v,20,3))[:,None];q0=q;V,q,X,ri=rim(v,q,w,.004,.012);B.add(V,q,X,np.vstack([c,np.tile(lin(color)*.5,(len(ri),1))]),COTTON,.92,"vest");B.parts[-1]["outer"]=len(q)-3*len(boundary(q0))
    for x in(-1,1): patch(B,(x*.105,1.07),.10,.10,lin(color)*.85,COTTON,.92,.011,6,6)
def uniform(B):
    s=B.s
    for x in(-1,1): box(B,np.array([x*.125,1.466,-.008])*s,np.array([.095,.008,.042])*s,"Clavicle"+("L" if x<0 else "R"),lin("#1a2533"),COTTON,.8)
    patch(B,(-.098,1.385),.032,.034,"#b59a4f",METAL,.35,.006,4,4);patch(B,(.098,1.37),.060,.016,"#c9c6bb",METAL,.5,.006,5,3)
