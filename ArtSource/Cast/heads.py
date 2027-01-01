import os,struct,numpy as np
ROOT=os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)),"..",".."))
NAMES="Ziad Seif Gomaa Hesham Essmat Fathallah Wageeh".split()
def load(n):
    """Read only. The WSHD v2 bytes are never rewritten."""
    d=open(f"{ROOT}/Assets/CastUnit/Data/Heads/{n}.wshd.bytes","rb").read()
    _,vc,ic,bs,uv=struct.unpack_from("<5i",d,4);f=np.frombuffer(d,"<f4",12,24)
    a=np.frombuffer(d,"<f4",vc*12,72).reshape(vc,12);t=np.frombuffer(d,"<i4",ic,72+vc*48).reshape(-1,3)
    o=72+vc*48+ic*4;B={}
    for _ in range(bs):
        l=d[o];B[d[o+1:o+1+l].decode()]=np.frombuffer(d,"<f4",vc*3,o+1+l).reshape(vc,3);o+=1+l+vc*12
    return dict(v=a[:,:3].astype(float),n=a[:,3:6],c=a[:,6:10],uv=a[:,10:12],t=t,eye=f[:3],chin=f[4],crown=f[5],skin=f[6:9],hair=f[9:12],shapes=B,hasuv=uv)
