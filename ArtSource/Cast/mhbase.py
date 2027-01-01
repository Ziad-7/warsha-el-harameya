"""Loader for the CC0 MakeHuman base mesh. Output: metres, Unity axes (left handed, +Y up, +Z forward, left = -X)."""
import json, os
import numpy as np
HERE=os.path.dirname(os.path.abspath(__file__)); V=os.path.join(HERE,"vendor","makehuman")

def load_obj():
    v=[];vt=[];faces=[];fuv=[];grp=[];names=[];g=None
    for line in open(os.path.join(V,"base.obj"),encoding="utf-8"):
        p=line.split()
        if not p: continue
        if p[0]=="v": v.append([float(x) for x in p[1:4]])
        elif p[0]=="vt": vt.append([float(x) for x in p[1:3]])
        elif p[0]=="g":
            n=" ".join(p[1:])
            if n not in names: names.append(n)
            g=names.index(n)
        elif p[0]=="f":
            a=[q.split("/") for q in p[1:]]
            i=[int(q[0])-1 for q in a]; t=[int(q[1])-1 if len(q)>1 and q[1] else 0 for q in a]
            if len(i)==3: i.append(i[2]); t.append(t[2])
            faces.append(i); fuv.append(t); grp.append(g)
    return np.array(v),np.array(vt),np.array(faces),np.array(fuv),np.array(grp),names

def target(name):
    idx=[];d=[]
    for line in open(os.path.join(V,name+".target"),encoding="utf-8"):
        if line[0]=="#" or not line.strip(): continue
        p=line.split(); idx.append(int(p[0])); d.append([float(x) for x in p[1:4]])
    return np.array(idx,int),np.array(d,float).reshape(-1,3)

def morph(v,mix):
    v=v.copy()
    for n,w in mix.items():
        if w:
            i,d=target(n); v[i]+=d*w
    return v

def skeleton(v):
    s=json.load(open(os.path.join(V,"default.mhskel"),encoding="utf-8"))
    J={k:v[ix].mean(0) for k,ix in s["joints"].items()}
    B={k:(J[b["head"]],J[b["tail"]],b["parent"]) for k,b in s["bones"].items()}
    return B

def weights(n):
    w=json.load(open(os.path.join(V,"default_weights.mhw"),encoding="utf-8"))["weights"]
    return {k:np.array(a) for k,a in w.items()}

def to_unity(p):
    """decimetres, MH faces +Z with its left at +X (right handed) -> metres, mirror X (left handed)."""
    p=np.asarray(p)*0.1
    return p*np.array([-1.0,1.0,1.0])
