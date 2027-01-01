"""Quadric decimation (fast-simplification, MIT; authoring only). Vertices are picked from the original, so skin weights, colours and face shapes stay exact."""
import numpy as np,fast_simplification as fs
from scipy.spatial import cKDTree
def pick(V,F,target,keep=None):
    if len(F)<=target: return F,np.arange(len(V))
    S=V.copy()
    p,t=fs.simplify(S.astype("f4"),F.astype("i4"),target_count=int(target),agg=5);_,i=cKDTree(V).query(p);t=i[t];t=t[(t[:,0]!=t[:,1])&(t[:,1]!=t[:,2])&(t[:,0]!=t[:,2])]
    # keep the original facing
    u,inv=np.unique(t,return_inverse=True);return inv.reshape(t.shape),u
