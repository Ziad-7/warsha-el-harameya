"""Hair built from overlapping locks. Each lock is a flattened, tapering tube that starts on the scalp, follows a combing direction,
falls with gravity, and is kept outside the skull and the clothes. The shader draws strands and the moving highlight along it."""
import numpy as np
from scipy.spatial import cKDTree
from cloth import vnorm,smooth
def unit(a): return a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-9)
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def scatter(p,w,n,seed):
    """Even spread of roots: farthest point sampling on the scalp."""
    i=np.where(w>.30)[0];r=np.random.RandomState(seed);c=[i[r.randint(len(i))]];d=np.linalg.norm(p[i]-p[c[0]],axis=1)
    for _ in range(n-1): k=d.argmax();c.append(i[k]);d=np.minimum(d,np.linalg.norm(p[i]-p[c[-1]],axis=1))
    return np.array(c)
def tubes(C,N,wid,thk,sides=4):
    """C: (locks,rings,3) centre lines. Returns verts, quads, (across,along,id) coordinates."""
    n,m=C.shape[:2];T=unit(np.gradient(C,axis=1));B=unit(np.cross(N,T));N=unit(np.cross(T,B));a=np.linspace(0,2*np.pi,sides+1)[:-1];c,s=np.cos(a),np.sin(a)
    V=C[:,:,None]+B[:,:,None]*(c[None,None,:,None]*wid[:,:,None,None])+N[:,:,None]*(s[None,None,:,None]*thk[:,:,None,None])
    L=np.cumsum(np.r_['1',np.zeros((n,1)),np.linalg.norm(np.diff(C,axis=1),axis=2)],1);U=np.stack([np.broadcast_to(c*.5+.5,(n,m,sides)),np.broadcast_to(L[:,:,None],(n,m,sides)),np.broadcast_to((np.arange(n)*.618%1)[:,None,None],(n,m,sides))],-1)
    q=[];i,r,j=np.meshgrid(np.arange(n),np.arange(m-1),np.arange(sides),indexing="ij");g=lambda r,j:(i*m+r)*sides+j%sides;q=np.stack([g(r,j),g(r+1,j),g(r+1,j+1),g(r,j+1)],-1).reshape(-1,4);V=V.reshape(-1,3)
    if (vnorm(V,q)*(V-np.repeat(C.reshape(-1,3),sides,0))).sum()<0: q=q[:,::-1]
    return V,q,U.reshape(-1,3)
def grow(skull,sn,scalp,body,o):
    """skull: scalp-side head vertices and normals in actor space; o: style."""
    r=np.random.RandomState(o.get("seed",1));c=np.array(o["centre"]);roots=scatter(skull,scalp,o["n"],o.get("seed",1));P=skull[roots].copy();n=len(P);m=o.get("rings",13);tr=cKDTree(skull);bt=cKDTree(body[0]) if body else None
    rel=P-c;part=o.get("part",.02);side=np.where(rel[:,0]>part,1.,-1.);front=st(.0,.07,rel[:,2]);top=st(.03,.085,rel[:,1]);L=o["length"]*(1+o.get("vary",.12)*r.normal(size=n));L*=1-o.get("frame",0.)*front
    N0=sn[roots];k=o.get("comb",np.array([1.,-.1,-.55]));back=st(.015,-.045,rel[:,2]);d=np.stack([side*k[0]*(1-.80*back)+rel[:,0]*3*back,k[1]-.9*back,k[2]*(1-.55*back)],1);d=unit(d-N0*(d*N0).sum(1,keepdims=True))
    lay=.005+o.get("volume",.012)*(.35+.65*r.rand(n))*(1-.15*top);step=L/(m-1);C=[P-N0*.003];tie=o.get("tie");phase=r.rand(n)*6.28;wave=o.get("wave",0.);freq=o.get("freq",28.)
    X=P+N0*.002;hold=np.zeros(n)
    for i in range(1,m):
        s=i/(m-1);dist,j=tr.query(X,4);w=1/(dist+1e-3);w/=w.sum(1,keepdims=True);Nq=unit((sn[j]*w[...,None]).sum(1));h=((X-(skull[j]*w[...,None]).sum(1))*Nq).sum(1);near=st(.05,.015,dist[:,0])
        if tie is not None and True:
            t=np.array(tie);to=t-X;q=np.linalg.norm(to,axis=1);hold=np.maximum(hold,st(.030,.012,q));aim=unit(to)*(1-hold)[:,None]+np.array(o.get("tail",[0,-1,-.25]))*hold[:,None];d=unit(d*.35+aim*.9)
        else:
            g=np.array([0,-1.,0]);out=np.stack([side*.55,0*side,-.55+0*side],1)*(st(.045,.075,X[:,2]-c[2]+.0)*st(.10,.06,abs(X[:,0]-c[0]))*st(c[1]+.06,c[1]+.02,X[:,1]))[:,None];d=unit(d*(.80-.25*(1-near)[:,]).reshape(-1,1)+g*(.20+.35*(1-near))[:,None]+out*.5)
        # slide along the skull, never through it, and settle on its layer
        d=d-Nq*np.minimum((d*Nq).sum(1),0)[:,None]*near[:,None];d=unit(d);X=X+d*(step*(1-.93*hold))[:,None];dist,j=tr.query(X,4);w=1/(dist+1e-3);w/=w.sum(1,keepdims=True);Nq=unit((sn[j]*w[...,None]).sum(1));h=((X-(skull[j]*w[...,None]).sum(1))*Nq).sum(1);goal=lay*st(0,.12,s)*(1-.75*hold);X+=Nq*(np.where(h<goal,goal-h,(goal-h)*.35*near*(1 if tie is None else .8)))[:,None]*st(.07,.045,dist[:,0])[:,None]
        if bt is not None:
            db,jb=bt.query(X);hb=((X-body[0][jb])*body[1][jb]).sum(1);pb=(hb<.010)&(db<.06);X[pb]+=body[1][jb[pb]]*(.010-hb[pb])[:,None]
        C.append(X.copy())
    C=np.stack(C,1);s=np.linspace(0,1,m)[None];side_=unit(np.cross(unit(np.gradient(C,axis=1)),unit(C-c)));amp=wave*st(.15,.6,s)
    C=C+side_*(amp*np.sin(freq*s*o["length"]+phase[:,None]))[...,None]+unit(C-c)*(amp*.7*np.cos(freq*s*o["length"]+phase[:,None]))[...,None]
    if tie is None and bt is not None:
        q=C.reshape(-1,3);db,jb=bt.query(q);hb=((q-body[0][jb])*body[1][jb]).sum(1);pb=(hb<.006)&(db<.06);q[pb]+=body[1][jb[pb]]*(.006-hb[pb])[:,None];C=q.reshape(C.shape)
    # Neighbouring locks fall together: without this every lock is its own rope.
    _,nb=cKDTree(P+np.stack([side*.05,0*side,0*side],1)).query(P+np.stack([side*.05,0*side,0*side],1),min(8,n));off=C-C[:,:1];g=o.get("clump",.72)*st(.05,.55,s)[...,None];off=off*(1-g)+off[nb].mean(1)*g;C=C[:,:1]+off
    wid=o.get("width",.010)*(.8+.4*r.rand(n))[:,None]*(st(-.04,.20,s)*(1-.45*st(.82,1.0,s)))*np.ones((n,m));thk=wid*o.get("flat",.38);N=unit(C-c)
    V,q,U=tubes(C,N,wid,thk,o.get("sides",4));root=np.repeat(np.repeat(s,n,0)[:,:,None],o.get("sides",4),2).ravel();tone=np.repeat(1+.20*r.normal(size=n).clip(-1.5,1.5),m*o.get("sides",4));return V,q,U,root,tone
def bun(c,R,n,seed,width=.012,rings=16):
    """Coiled knot: locks wound around a squashed ball."""
    r=np.random.RandomState(seed);t=np.linspace(0,1,rings);C=[]
    for i in range(n): a0=r.rand()*6.28;k=r.normal(size=3);k/=np.linalg.norm(k);u=unit(np.cross(k,[.3,1,.2]));w=np.cross(k,u);a=a0+t*4.4;h=(i/(n-1)-.5)*1.3;C.append(c+(np.cos(a)[:,None]*u+np.sin(a)[:,None]*w)*R*np.sqrt(max(.1,1-h*h))+k*R*h*.8)
    C=np.array(C);C[...,2]=c[2]+(C[...,2]-c[2])*.72;wid=np.broadcast_to(width*np.sin(np.pi*np.clip(t*.9+.05,0,1))**.5,(n,rings)).copy();V,q,U=tubes(C,unit(C-c),wid,wid*.45);return V,q,U,np.repeat(np.tile(t,n),4),np.ones(len(V))
