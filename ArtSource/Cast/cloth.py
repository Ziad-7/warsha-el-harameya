"""Small quad-mesh kit: Catmull-Clark, garment drape solver, rims, patches."""
import numpy as np
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix
def compact(f,*arr):
    u,inv=np.unique(f,return_inverse=True);return inv.reshape(f.shape),[a[u] for a in arr],u
def edges(f):
    e=np.vstack([f[:,[i,(i+1)%4]] for i in range(4)]);e=e[e[:,0]!=e[:,1]];s=np.sort(e,1);u,inv,c=np.unique(s,axis=0,return_inverse=True,return_counts=True);return u,c,inv.ravel(),e
def adj(n,e,w=None):
    d=np.ones(len(e)) if w is None else w
    return coo_matrix((np.r_[d,d],(np.r_[e[:,0],e[:,1]],np.r_[e[:,1],e[:,0]])),shape=(n,n)).tocsr()
def boundary(f):
    """Directed boundary edges, in face winding."""
    u,c,inv,e=edges(f);return e[c[inv]==1]
def vnorm(v,f):
    n=np.zeros_like(v)
    a,b,c,d=(v[f[:,i]] for i in range(4));q=np.cross(c-a,d-b)
    for i in range(4): np.add.at(n,f[:,i],q)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
def smooth(x,f,it,k=.5,hold=None):
    n=len(x);e,c,_,_=edges(f);A=adj(n,e);d=np.maximum(np.asarray(A.sum(1)).ravel(),1)
    be=e[c==1];isb=np.zeros(n,bool);isb[be.ravel()]=True;Ab=adj(n,be) if len(be) else None
    for _ in range(it):
        y=(A@x)/d.reshape(-1,*([1]*(x.ndim-1)))
        if Ab is not None:
            db=np.maximum(np.asarray(Ab.sum(1)).ravel(),1);yb=(Ab@x)/db.reshape(-1,*([1]*(x.ndim-1)));y[isb]=yb[isb]
        z=x+k*(y-x)
        if hold is not None: z[hold]=x[hold]
        x=z
    return x
def subdivide(X,f):
    """Catmull-Clark on stacked attributes X (n,k); boundaries use the cubic curve rule."""
    n=len(X);tri=f[:,2]==f[:,3];fp=X[f].mean(1);fp[tri]=X[f[tri][:,:3]].mean(1)
    u,c,inv,e=edges(f);m=len(u)
    fi=np.concatenate([np.arange(len(f))[f[:,i]!=f[:,(i+1)%4]] for i in range(4)])
    es=np.zeros((m,X.shape[1]));np.add.at(es,inv,fp[fi]);mid=(X[u[:,0]]+X[u[:,1]])/2
    ep=np.where((c==2)[:,None],(mid*2+es)/4,mid)
    val=np.zeros(n);np.add.at(val,u.ravel(),1);Fs=np.zeros_like(X);Rs=np.zeros_like(X);nf=np.zeros(n)
    for i in range(4):
        s=slice(None) if i<3 else ~tri
        np.add.at(Fs,f[s,i],fp[s]);np.add.at(nf,f[s,i],1)
    for i in(0,1): np.add.at(Rs,u[:,i],mid)
    k=np.maximum(val,1)[:,None];vp=(Fs/np.maximum(nf,1)[:,None]+2*Rs/k+(k-3)*X)/k
    b=u[c==1]
    if len(b):
        isb=np.zeros(n,bool);isb[b.ravel()]=True;S=np.zeros_like(X);np.add.at(S,b[:,0],X[b[:,1]]);np.add.at(S,b[:,1],X[b[:,0]]);q=np.zeros(n);np.add.at(q,b.ravel(),1)
        vp[isb]=np.where((q==2)[:,None],X*.75+S*.125,X)[isb]
    eid=np.full((len(f),4),-1);pos=0
    for i in range(4):
        r=np.where(f[:,i]!=f[:,(i+1)%4])[0];eid[r,i]=inv[pos:pos+len(r)];pos+=len(r)
    N=[vp,ep,fp];oe=n;of=n+m;out=[]
    for i in range(4):
        r=np.arange(len(f)) if i<3 else np.where(~tri)[0]
        pe=eid[r,(i-1)%4].copy();z=pe<0;pe[z]=eid[r[z],(i-2)%4]
        ne=eid[r,i].copy();z=ne<0;ne[z]=eid[r[z],(i+1)%4]
        out.append(np.stack([f[r,i],oe+ne,of+r,oe+pe],1))
    return np.vstack(N),np.vstack(out)
def drape(g,f,body,bn,ease,slack,it=60,grav=.0002,stiff=.35,pin=None,seed=0,room=.9):
    """Quasi-static cloth. slack>0 makes rest lengths longer than the shell, so the surplus buckles into folds.
    The cloth may move only between the body and `room` times its ease outside the cut, so it cannot sag or tear."""
    n=len(g);e,c,_,_=edges(f);L=np.linalg.norm(g[e[:,0]]-g[e[:,1]],axis=1);sl=(slack[e[:,0]]+slack[e[:,1]])/2;rest=L*(1+sl)
    q=f[f[:,2]!=f[:,3]];dg=np.vstack([q[:,[0,2]],q[:,[1,3]]]);Ld=np.linalg.norm(g[dg[:,0]]-g[dg[:,1]],axis=1)*(1+(slack[dg[:,0]]+slack[dg[:,1]])/2)
    E=np.vstack([e,dg]);Rr=np.r_[rest,Ld];A=adj(n,e);deg=np.asarray(A.sum(1)).ravel()[:,None];val=np.bincount(E.ravel(),minlength=n)[:,None]
    Bm=coo_matrix((np.r_[-np.ones(len(E)),np.ones(len(E))],(np.r_[E[:,0],E[:,1]],np.tile(np.arange(len(E)),2))),shape=(n,len(E))).tocsr()
    x=g.copy();hold=np.zeros(n,bool) if pin is None else pin;d0=((g-body)*bn).sum(1);lo=np.minimum(ease,d0);hi=d0+np.maximum(ease,.004)*room;tl=np.maximum(ease,.004)*1.6
    for i in range(it):
        x[:,1]-=grav
        for _ in range(3):
            d=x[E[:,0]]-x[E[:,1]];l=np.maximum(np.linalg.norm(d,axis=1),1e-9);x=x+(Bm@(d*((l-Rr)/l*.5)[:,None]))/val*1.6
            lap=(A@x)/deg-x;x=x+lap*stiff*.15
        m=x-g;k=(m*bn).sum(1);t=m-bn*k[:,None];tn=np.linalg.norm(t,axis=1);t*=np.minimum(1,tl/np.maximum(tn,1e-9))[:,None];k=np.clip(k,lo-d0,hi-d0);x=g+t+bn*k[:,None];x[hold]=g[hold]
    return x
def rim(V,f,X,th=.004,depth=.022,mask=None):
    """Turn the cloth edge inward so openings have thickness and a hem inside. Returns extra rows."""
    b=boundary(f);n=vnorm(V,f);vs=np.unique(b)
    if mask is not None: vs=vs[mask[vs]];b=b[mask[b].all(1)]
    if not len(b): return V,f,X,np.zeros(0,int)
    e,_,_,_=edges(f);A=adj(len(V),e);d=np.asarray(A.sum(1)).ravel()[:,None];inw=(A@V)/d-V
    nb=adj(len(V),b);tg=np.zeros_like(V);np.add.at(tg,b[:,0],V[b[:,1]]-V[b[:,0]]);np.add.at(tg,b[:,1],V[b[:,1]]-V[b[:,0]])
    tg/=np.maximum(np.linalg.norm(tg,axis=1,keepdims=True),1e-9);inw=np.cross(n,tg);inw*=np.sign(((A@V/d-V)*inw).sum(1,keepdims=True))
    k=len(V);mp=np.full(k,-1);mp[vs]=np.arange(len(vs))
    r=[V[vs]+inw[vs]*(-.0015)-n[vs]*th*.5,V[vs]-n[vs]*th+inw[vs]*.002,V[vs]-n[vs]*(th+.002)+inw[vs]*depth];nv=np.vstack([V]+r);F=[f]
    a,bb=b[:,0],b[:,1];pa,pb=a,bb
    for i in range(3):
        qa,qb=k+i*len(vs)+mp[a],k+i*len(vs)+mp[bb];F.append(np.stack([pb,pa,qa,qb],1));pa,pb=qa,qb
    return nv,np.vstack(F),np.vstack([X]+[X[vs]]*3),np.arange(k,len(nv))
def chain(b):
    """Order directed edges into chains (list of vertex arrays, closed flag)."""
    nx=dict(b);st=set(nx)-set(nx.values());out=[];left=dict(nx)
    while left:
        s=next((x for x in st if x in left),None);closed=s is None
        if closed: s=next(iter(left))
        c=[s];x=s
        while x in left: x2=left.pop(x);c.append(x2);x=x2
        if closed: c=c[:-1]
        out.append((np.array(c),closed))
    return out
def grid(nu,nv,closed=False):
    i,j=np.meshgrid(np.arange(nu if closed else nu-1),np.arange(nv-1),indexing="ij");a=i*nv+j;b=((i+1)%nu)*nv+j
    return np.stack([a.ravel(),b.ravel(),b.ravel()+1,a.ravel()+1],1)
class Surf:
    """Nearest-surface lookup so sewn pieces follow the garment."""
    def __init__(s,V,f,X): s.V=V;s.N=vnorm(V,f);s.X=X;s.t=cKDTree(V)
    def at(s,p,k=6):
        d,i=s.t.query(p,k);w=1/(d+1e-4)**2;w/=w.sum(1,keepdims=True);q=(s.V[i]*w[...,None]).sum(1);n=(s.N[i]*w[...,None]).sum(1);n/=np.linalg.norm(n,axis=1,keepdims=True)
        o=p-((p-q)*n).sum(1,keepdims=True)*n;return o,n,(s.X[i]*w[...,None]).sum(1)
def clip(f,X,phi,snap=.3):
    """Exact cut: keep phi<=0. Vertices close to the line slide onto it, other faces are split, so no slivers or stair steps."""
    X=X.copy();phi=phi.copy();u,_,_,_=edges(f);a,b=u[:,0],u[:,1];pa,pb=phi[a].copy(),phi[b].copy();cr=pa*pb<0;a,b,pa,pb=a[cr],b[cr],pa[cr],pb[cr]
    X0=X.copy();best=np.full(len(X),snap)
    for p,q,fp,fq in((a,b,pa,pb),(b,a,pb,pa)):
        t=fp/(fp-fq)
        for i in np.argsort(-t):
            if t[i]<best[p[i]]: best[p[i]]=t[i];X[p[i]]=X0[p[i]]*(1-t[i])+X0[q[i]]*t[i];phi[p[i]]=0
    cache={};new=[];out=[];n=len(X)
    def cross(i,j):
        k=(min(i,j),max(i,j))
        if k not in cache: t=phi[i]/(phi[i]-phi[j]);cache[k]=n+len(new);new.append(X[i]*(1-t)+X[j]*t)
        return cache[k]
    s=phi[f];keepall=(s<=0).all(1);drop=(s>=0).all(1)&~keepall;out.append(f[keepall&~(s==0).all(1)])
    ex=[]
    for q in f[~keepall&~drop]:
        q=list(dict.fromkeys(q.tolist()));p=[]
        for i in range(len(q)):
            c,d=q[i],q[(i+1)%len(q)]
            if phi[c]<=0: p.append(c)
            if phi[c]*phi[d]<0: p.append(cross(c,d))
        if len(p)==3: ex.append(p+[p[2]])
        elif len(p)==4: ex.append(p)
        elif len(p)>=5: ex.append(p[:4]);ex.append([p[0],*p[3:5],p[4]]); ex+=[[p[0],p[i],p[i+1],p[i+1]] for i in range(4,len(p)-1)]
    f=np.vstack([out[0]]+([np.array(ex)] if ex else []));X=np.vstack([X]+([np.array(new)] if new else []));f2,(X,),_=compact(f,X);return f2,X

def mend(v,f,centres,R):
    """Rebuild a round patch on the front from the surface around it. The anatomy has dense vertex poles at the nipples and navel;
    uniform smoothing shrinks those less than the cloth beside them and leaves a cone. A thin plate through the ring outside the
    patch does not care how the vertices are spaced."""
    from scipy.interpolate import RBFInterpolator
    v=v.copy();used=np.zeros(len(v),bool);used[np.unique(f)]=True
    for x,y in centres:
        d=np.hypot(v[:,0]-x,v[:,1]-y);fr=used&(v[:,2]>.02);r=np.where(fr&(d>R)&(d<R*1.9))[0];i=np.where(fr&(d<R*1.25))[0]
        if len(r)<12 or not len(i): continue
        if len(r)>160: r=r[np.linspace(0,len(r)-1,160).astype(int)]
        z=RBFInterpolator(v[r][:,:2],v[r,2],kernel="thin_plate_spline",smoothing=1e-6,degree=1)(v[i][:,:2]);u=np.clip((R*1.25-d[i])/(R*.35),0,1);v[i,2]+=(z-v[i,2])*u*u*(3-2*u)
    return v
def rounded(v,f,centres,R):
    """Low-pass a fuller curve under cloth: a quartic through the patch, weighted by area instead of by vertex density."""
    v=v.copy();used=np.zeros(len(v),bool);used[np.unique(f)]=True
    for x,y in centres:
        d=np.hypot(v[:,0]-x,v[:,1]-y);i=np.where(used&(v[:,2]>.02)&(d<R*1.25))[0]
        if len(i)<20: continue
        a,b=(v[i,0]-x)/R,(v[i,1]-y)/R;A=np.stack([a**p*b**q for p in range(4) for q in range(4-p)],1);cell=np.round(np.stack([a,b],1)*4).astype(int);_,inv,cnt=np.unique(cell,axis=0,return_inverse=True,return_counts=True);w=(1/cnt[inv.ravel()])**.5
        k,*_=np.linalg.lstsq(A*w[:,None],v[i,2]*w,rcond=None);u=np.clip((R*1.2-d[i])/(R*.55),0,1);v[i,2]+=(A@k-v[i,2])*u*u*(3-2*u)
    return v
def tent(h,sel,s,top=1.40,low=.9,amount=1.,drop=.10):
    """Cloth is not skin. Around the trunk it takes the shortest way, bridging the sternum and the small of the back, and below
    the fullest point it falls nearly straight instead of following the ribs back in."""
    from scipy.spatial import ConvexHull
    h=h.copy();c=np.array([0,-.005*s]);ys=np.arange(low*s,top*s,.015*s);A=np.linspace(-np.pi,np.pi,121)[:-1];D=np.stack([np.sin(A),np.cos(A)],1);R=np.zeros((len(ys),len(A)));t=h[sel]
    for i,y in enumerate(ys):
        p=t[abs(t[:,1]-y)<.014*s][:,[0,2]]-c
        if len(p)<12: R[i]=R[i-1] if i else 0;continue
        k=p[ConvexHull(p).vertices];n=np.roll(k,-1,0)-k;n=np.stack([n[:,1],-n[:,0]],1);n/=np.linalg.norm(n,axis=1,keepdims=True);b=(n*k).sum(1);g=D@n.T;R[i]=np.where(g>1e-6,b/np.maximum(g,1e-6),9).min(1)
    chest=int(np.argmin(abs(ys-1.30*s)))
    for i in range(chest-1,-1,-1): R[i]=np.maximum(R[i],R[i+1]-drop*.015*s)
    K=np.array([.25,.5,.25]);R=sum(k*np.roll(R,j,1) for j,k in zip((-1,0,1),K));R[1:-1]=.25*R[:-2]+.5*R[1:-1]+.25*R[2:]
    from scipy.ndimage import map_coordinates
    a=np.arctan2(t[:,0],t[:,2]-c[1]);r=np.hypot(t[:,0],t[:,2]-c[1]);q=map_coordinates(np.hstack([R,R[:,:1]]),[np.clip((t[:,1]-ys[0])/(ys[1]-ys[0]),0,len(ys)-1),(a+np.pi)/(2*np.pi)*120],order=1)
    st=lambda a_,b_,x:(lambda u:u*u*(3-2*u))(np.clip((x-a_)/(b_-a_),0,1))
    w=amount*st(top*s,(top-.06)*s,t[:,1])*(1-st(.10*s,.15*s,abs(t[:,0]))*st(1.26*s,1.33*s,t[:,1]))
    k=1+(np.maximum(q,r)/np.maximum(r,1e-6)-1)*w;t=t.copy();t[:,0]*=k;t[:,2]=c[1]+(t[:,2]-c[1])*k;h[sel]=t;return h
