"""Fits the CC0 body to one character: proportions, game rig joints, and the jaw of the untouched head scan."""
import numpy as np, mhbase as mh, heads as H
from scipy.spatial import cKDTree
OBJ=None
def base():
    global OBJ
    if OBJ is None: OBJ=mh.load_obj()
    return OBJ
def unit(a): return a/np.linalg.norm(a)
# Rig bones. The first 29 keep the order CastSkeleton has always used; the rest are appended.
BONES=["Hips","Spine","Chest","Neck","Head"]
for S in "LR": BONES+=[b+S for b in("Clavicle","UpperArm","Forearm","Hand","Thumb","Index","Middle","RingPinky")]
for S in "LR": BONES+=[b+S for b in("Thigh","Shin","Foot","Toe")]
for S in "LR": BONES+=[b+S for b in("ForearmTwist","Thumb2","Thumb3","Index2","Index3","Middle2","Middle3","Ring2","Ring3","Pinky","Pinky2","Pinky3")]
IX={b:i for i,b in enumerate(BONES)}
def rigmap(k):
    S=k[-1] if k.endswith((".L",".R")) else "";b=k[:-2] if S else k
    T={"root":"Hips","pelvis":"Hips","spine05":"Hips","spine04":"Spine","spine03":"Spine","spine02":"Spine","spine01":"Chest","breast":"Chest","neck01":"Neck","neck02":"Neck"}
    if b in T: return T[b]
    A={"clavicle":"Clavicle","shoulder01":"Clavicle","upperarm01":"UpperArm","upperarm02":"UpperArm","lowerarm01":"Forearm","lowerarm02":"ForearmTwist","wrist":"Hand",
       "finger1-1":"Thumb","finger1-2":"Thumb2","finger1-3":"Thumb3","finger2-1":"Index","finger2-2":"Index2","finger2-3":"Index3","finger3-1":"Middle","finger3-2":"Middle2","finger3-3":"Middle3",
       "finger4-1":"RingPinky","finger4-2":"Ring2","finger4-3":"Ring3","finger5-1":"Pinky","finger5-2":"Pinky2","finger5-3":"Pinky3",
       "upperleg01":"Thigh","upperleg02":"Thigh","lowerleg01":"Shin","lowerleg02":"Shin","foot":"Foot"}
    if b in A: return A[b]+S
    if b.startswith("metacarpal"): return "Hand"+S
    if b.startswith("toe"): return "Toe"+S
    return "Head"
def rig_rest(s,sw=1.,heel=0.):
    """Rest joints of the game rig (arms hang straight down). Shoulders sit lower than the old rig: real clavicle height."""
    J={"Hips":(0,.95,0),"Spine":(0,1.08,0),"Chest":(0,1.32,0),"Neck":(0,1.50,.01),"Head":(0,1.595,.02)}
    for S,x in(("L",-1),("R",1)):
        J["Clavicle"+S]=(x*.045,1.440,.005);J["UpperArm"+S]=(x*.185*sw,1.413,0);J["Forearm"+S]=(x*.185*sw,1.128,0);J["Hand"+S]=(x*.185*sw,.863,0)
        J["Thigh"+S]=(x*.098,.95,0);J["Shin"+S]=(x*.098,.515,0);J["Foot"+S]=(x*.098,.08,0);J["Toe"+S]=(x*.098,.035,.135)
    o={k:np.array(p)*s for k,p in J.items()}
    if heel:       # shoes lift the ankle; the shin loses what the heel adds, so hips and everything above stay put
        for S in "LR": o["Foot"+S][1]+=heel;o["Toe"+S][1]+=heel*.25
    return o
def frame(y,zhint):
    """Rotation matrix columns x,y,z. Bones run along local -Y."""
    y=unit(y);z=unit(zhint-y*np.dot(zhint,y));return np.stack([np.cross(y,z),y,z],1)
def fit(name,mix,s,sw=1.,neck=1.,headback=0.,heel=0.,ownhead=False):
    v,vt,f,fuv,g,names=base();v=mh.morph(v,mix);B=mh.skeleton(v);u=mh.to_unity(v)
    b=f[g==0][:,::-1];uv=fuv[g==0][:,::-1];t3=b[:,0]==b[:,1];b[t3]=np.roll(b[t3],-1,1);uv[t3]=np.roll(uv[t3],-1,1);foot=u[np.unique(b)][:,1].min();u=u-[0,foot,0];P={k:mh.to_unity(x[0])-[0,foot,0] for k,x in B.items()};Q={k:mh.to_unity(x[1])-[0,foot,0] for k,x in B.items()}
    n=len(u);W=np.zeros((n,len(BONES)))
    for k,a in mh.weights(n).items(): W[a[:,0].astype(int),IX[rigmap(k)]]+=a[:,1]
    W/=np.maximum(W.sum(1,keepdims=True),1e-9)
    R=rig_rest(s,sw,heel)
    # Torso: one smooth vertical map keeps the ribcage shape, arms and legs follow their own segments.
    hip=(P["upperleg01.L"]+P["upperleg01.R"])/2
    ys=np.array([0,hip[1],P["neck01"][1]]);yt=np.array([0,R["Hips"][1],R["Neck"][1]])
    k=yt[2]/ys[2]
    def torso(p): return np.stack([p[...,0]*k*sw,np.interp(p[...,1],ys,yt)+np.maximum(p[...,1]-ys[2],0)*k,p[...,2]*k-.010*s],-1)
    G={}   # rig bone -> (bind rotation, bind position, affine map)
    I=np.eye(3)
    for j in("Hips","Spine","Chest","Neck","Head"): G[j]=(I,R[j],torso)
    def seg(a0,a1,b0,b1,rad):
        d=unit(a1-a0);L=np.linalg.norm(b1-b0)/np.linalg.norm(a1-a0);e=unit(b1-b0)
        c=np.dot(d,e);x=np.cross(d,e);K=np.array([[0,-x[2],x[1]],[x[2],0,-x[0]],[-x[1],x[0],0]]);Rr=np.eye(3)+K+K@K/(1+c)
        M=Rr@(rad*(np.eye(3)-np.outer(d,d))+L*np.outer(d,d));return lambda p:(p-a0)@M.T+b0
    for S in "LR":
        q="."+S;x=-1 if S=="L" else 1
        sh,el,wr=P["upperarm01"+q],P["lowerarm01"+q],P["wrist"+q]
        sh2=R["UpperArm"+S];du,df=unit(el-sh),unit(wr-el);Lu=np.linalg.norm(R["Forearm"+S]-sh2);Lf=np.linalg.norm(R["Hand"+S]-R["Forearm"+S])
        el2=sh2+du*Lu;wr2=el2+df*Lf
        G["Clavicle"+S]=(I,R["Clavicle"+S],lambda p,a=torso(sh),c=sh2:torso(p)+(c-a))
        fu=frame(-du,df);ff=frame(-df,-du)
        # the forearm frame must share the elbow hinge (local X) of the upper arm
        ff=np.stack([fu[:,0],-df,np.cross(fu[:,0],-df)],1)
        G["UpperArm"+S]=(fu,sh2,seg(sh,el,sh2,el2,k));mf=seg(el,wr,el2,wr2,k);G["Forearm"+S]=(ff,el2,mf);G["ForearmTwist"+S]=(ff,(el2+wr2)/2,mf)
        mh_=lambda p,a=wr,c=wr2:(p-a)*k+c
        kn={d:mh_(P[f"finger{d}-1"+q]) for d in(1,2,3,4,5)}
        hd=unit(kn[3]-wr2);H_=frame(-hd,kn[2]-kn[5]);G["Hand"+S]=(H_,wr2,mh_)
        for d,nm in((1,"Thumb"),(2,"Index"),(3,"Middle"),(4,"Ring"),(5,"Pinky")):
            pts=[mh_(P[f"finger{d}-{i}"+q]) for i in(1,2,3)]+[mh_(Q[f"finger{d}-3"+q])]
            hinge=H_[:,2]
            if d==1:
                hinge=unit(np.cross(pts[1]-pts[0],pts[3]-pts[1]));hinge=hinge*np.sign(np.dot(hinge,np.cross(-H_[:,1],H_[:,0]*-x)) or 1)
            for i in range(3):
                nmi=("RingPinky" if nm=="Ring" and i==0 else nm+("" if i==0 else str(i+1)))+S
                G[nmi]=(frame(-(pts[i+1]-pts[i]),hinge),pts[i],mh_)
        th,kn_,an=P["upperleg01"+q],P["lowerleg01"+q],P["foot"+q]
        th2=R["Thigh"+S];a,bb=unit(kn_-th),unit(an-kn_);Lt=np.linalg.norm(R["Shin"+S]-th2);Ls=np.linalg.norm(R["Foot"+S]-R["Shin"+S]);kn2=th2+a*Lt;an2=kn2+bb*Ls
        G["Thigh"+S]=(frame(-a,np.array([0,0,1.])),th2,seg(th,kn_,th2,kn2,k));G["Shin"+S]=(frame(-bb,np.array([0,0,1.])),kn2,seg(kn_,an,kn2,an2,k))
        fm=lambda p,a=an,c=an2:(p-a)*k+c
        fd=Q["foot"+q]-an;yaw=np.arctan2(fd[0],fd[2]);Fy=np.array([[np.cos(yaw),0,np.sin(yaw)],[0,1,0],[-np.sin(yaw),0,np.cos(yaw)]])
        G["Foot"+S]=(Fy,an2,fm);G["Toe"+S]=(Fy,an2+Fy@np.array([0,-.045,.135])*s,fm)
    # Head: put the generic skull inside the scan (eyes and chin), so the throat rises into the real jaw.
    h=H.load(name) if name in H.NAMES else None
    hp=R["Head"]+[0,0,-headback]
    if h is not None:
        eye=h["eye"]+hp;chin=h["chin"]+hp[1]
        me=(P["eye.L"]+P["eye.R"])/2;mc=u[np.unique(b)];mc=mc[(abs(mc[:,0])<.01)&(mc[:,2]>me[2]-.01)&(mc[:,1]<me[1]-.06)&(mc[:,1]>me[1]-.14)];my=mc[mc[:,2].argmax()][1]
        sc=np.clip((eye[1]-chin)/(me[1]-my),.9,1.15)*.985
        G["Head"]=(I,R["Head"],lambda p:(p-me)*[sc,sc,sc]+eye-[0,0,.012])
    if ownhead:       # same mapping as women_faces.geometry, so face and throat are one surface
        me=(P["eye.L"]+P["eye.R"])/2;G["Head"]=(I,R["Head"],lambda p:(p-me)*s*1.01+[0,.064,.095]+hp)
    G["Neck"]=(I,R["Neck"],torso)
    out=np.zeros_like(u)
    for j,bn in enumerate(BONES):
        w=W[:,j:j+1]
        if (w>0).any(): out+=w*G[bn][2](u)
    if neck!=1.:   # thicken or slim the neck about its own axis
        y0,y1=R["Neck"][1]-.02,hp[1]+.0;t=np.clip(1-abs((out[:,1]-(y0+y1)/2)/(.085)),0,1);t=t*t*(3-2*t);c=np.array([0,0,R["Neck"][2]-.01])
        m=(W[:,IX["Neck"]]+W[:,IX["Head"]]+W[:,IX["Chest"]]>.5);a=(1+(neck-1)*t)[:,None];out[m]=np.where(True,np.stack([out[m,0]*a[m,0],out[m,1],(out[m,2]-c[2])*a[m,0]+c[2]],1),out[m])
    if heel:          # the foot slopes down from the raised heel to the ball
        for S in "LR": w=(W[:,IX["Foot"+S]]+W[:,IX["Toe"+S]]);z=(out-G["Foot"+S][1])@G["Foot"+S][0][:,2];t=np.clip((z+.02*s)/(.125*s),0,1);out[:,1]-=heel*t*t*(3-2*t)*w
    return dict(v=out,W=W,f=b,fuv=uv,vt=vt,G=G,R=R,s=s,head=h,hp=hp,src=u)
def quads2tris(q): return np.vstack([q[:,[0,1,2]],q[q[:,2]!=q[:,3]][:,[0,2,3]]])
