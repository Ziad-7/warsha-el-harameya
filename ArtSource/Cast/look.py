import sys,numpy as np,preview as P,wardrobe as Wd,heads as H,fit as F,time
import scipy.sparse as sp,scipy.sparse.csgraph as cg
def scan(h):
    _,inv=np.unique(np.round(h["v"],5),axis=0,return_inverse=True);inv=inv.ravel();t=h["t"];e=np.vstack([t[:,[0,1]],t[:,[1,2]]]);N=inv.max()+1
    _,l=cg.connected_components(sp.coo_matrix((np.ones(len(e)),(inv[e[:,0]],inv[e[:,1]])),shape=(N,N)));l=l[inv];bc=np.bincount(l);cone=[c for c in range(len(bc)) if bc[c]==121]
    return t[~np.isin(l[t[:,0]],cone)]
_tex={}
def headpart(n,h,hp):
    import repair;h=repair.apply(h,n)
    c=h["c"][:,:3]
    if h["hasuv"]:
        from PIL import Image
        im=np.asarray(Image.open(f"{H.ROOT}/Assets/CastUnit/Textures/Face_{n}.png").convert("RGB"))/255.;a=h["uv"];c=im[np.clip(((1-a[:,1])*im.shape[0]).astype(int),0,im.shape[0]-1),np.clip((a[:,0]*im.shape[1]).astype(int),0,im.shape[1]-1)]**2.2*c
    return (h["v"]+hp,scan(h),c,h["n"])
def parts(B,n):
    r=[(p["V"],F.quads2tris(p["f"]),p["col"],None) for p in B.parts];h=B.r["head"]
    if h is not None: r.append(headpart(n,h,B.r["hp"]))
    return r
def sheet(n,out,dense=1):
    t=time.time();B=Wd.dress(n,dense);p=parts(B,n);print(n,"%.1fs"%(time.time()-t),"tris",sum(len(a[1]) for a in p[:-1]),{k["name"]:len(k["f"])*2 for k in B.parts})
    a=P.row([P.render(p,y,(0,.9,0),1.95,(470,800)) for y in(0,40,90,180)])
    b=P.row([P.render(p,0,(0,1.35,0),.75,(626,600)),P.render(p,45,(0,1.45,0),.55,(626,600)),P.render(p,-20,(-.48,.95,.12),.45,(628,600),dist=3)])
    P.col([a,b]).save(out);return B
if __name__=="__main__":
    for n in sys.argv[2:]: sheet(n,f"{sys.argv[1]}/look_{n}.png")
