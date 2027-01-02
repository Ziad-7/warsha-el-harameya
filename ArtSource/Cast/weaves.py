"""Tileable cloth, leather and hair detail at real size. One tile is TILE metres of cloth; the shader multiplies cut coordinates by 1/TILE.
   python weaves.py  ->  Assets/CastUnit/Textures/Tex_Weave_*.png  (normal in RG, height in B, cavity in A; linear)"""
import numpy as np,os
from PIL import Image
from scipy.ndimage import gaussian_filter,distance_transform_edt
OUT=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","..","Assets","CastUnit","Textures");CAL=os.path.join(OUT,"..","Calibration");os.makedirs(CAL,exist_ok=True);N=512
TILE=dict(Cotton=.032,Denim=.040,Knit=.060,Leather=.090)      # metres covered by one tile
y,x=np.mgrid[0:N,0:N]/N
def fbm(seed,lo,hi):
    r=np.random.RandomState(seed);f=np.fft.fft2(r.normal(size=(N,N)));k=np.hypot(np.fft.fftfreq(N)[:,None]*N,np.fft.fftfreq(N)[None]*N);f*=(k>lo)*(k<hi)/np.maximum(k,1);o=np.fft.ifft2(f).real;return o/o.std()
def save(name,h,mm,cav=None):
    """h: relief in millimetres."""
    px=TILE[name]*1000/N;dx=(np.roll(h,-1,1)-np.roll(h,1,1))/(2*px);dy=(np.roll(h,-1,0)-np.roll(h,1,0))/(2*px);n=np.stack([-dx,-dy,np.ones_like(h)],-1);n/=np.linalg.norm(n,axis=-1,keepdims=True);b=gaussian_filter(h,6,mode="wrap");c=np.clip(.5+(h-b)/max(1e-6,4*(h-b).std()),0,1);hh=(h-h.min())/np.ptp(h)
    a=np.stack([n[...,0]*.5+.5,n[...,1]*.5+.5,hh,c],-1);Image.fromarray((a[::-1]*[1,1,1,1]*255+.5).astype("u1"),"RGBA").save(f"{OUT}/Tex_Weave_{name}.png");small=np.stack([n[...,0]*.5+.5,n[...,1]*.5+.5,n[...,2]*.5+.5],-1);Image.fromarray((small[::-1]*255+.5).astype("u1")).resize((256,256),Image.BOX).save(f"{CAL}/Cal_{name}_N.png");print(name,"%.0f mm tile, slope rms %.2f"%(TILE[name]*1000,np.sqrt(dx**2+dy**2).mean()))
def threads(n,k,seed):
    """Over-under weave: n threads each way, k = shift per row (1 plain, 2 twill 2/1...)."""
    u,v=x*n,y*n;iu,iv=np.floor(u).astype(int),np.floor(v).astype(int);fu,fv=u-iu-.5,v-iv-.5;r=np.random.RandomState(seed);tw,tf=1+.18*r.normal(size=n),1+.18*r.normal(size=n)
    return iu,iv,fu,fv,tw[iu%n],tf[iv%n]
iu,iv,fu,fv,a,b=threads(64,1,1);over=(iu+iv)%2==0;warp=np.sqrt(np.clip(1-(2*fu)**2*.9,0,1))*a*np.cos(fv*np.pi*.9);weft=np.sqrt(np.clip(1-(2*fv)**2*.9,0,1))*b*np.cos(fu*np.pi*.9);save("Cotton",np.where(over,warp,weft)*.055+fbm(2,2,14)*.008+fbm(3,40,160)*.006,1)
iu,iv,fu,fv,a,b=threads(48,2,4);over=(iu+iv)%3!=0;warp=np.sqrt(np.clip(1-(2*fu)**2*.9,0,1))*a;weft=np.sqrt(np.clip(1-(2*fv)**2*.9,0,1))*b*.7;save("Denim",np.where(over,warp,weft-.45)*.11+fbm(5,2,10)*.012,1)
n=22;u=x*n;iu=np.floor(u).astype(int);fu=u-iu;v=y*n*1.25//1+0*y;vv=y*28;side=np.where(fu<.5,-1,1);d=abs(fu-.25-(fu>=.5)*.5)*4;loop=np.sqrt(np.clip(1-d**2*.85,0,1))*(.62+.38*np.cos(2*np.pi*(vv+side*(.5-abs(fu-.5))*1.3)));rib=.25*np.cos(2*np.pi*x*n/2);save("Knit",loop*.34+rib*.05+fbm(6,40,200)*.02,1)
r=np.random.RandomState(7);p=r.rand(1500,2);g=np.ones((N,N),bool);from scipy.spatial import cKDTree
q=np.vstack([p+[i,j] for i in(-1,0,1) for j in(-1,0,1)]);dd,_=cKDTree(q).query(np.stack([y.ravel(),x.ravel()],1),2);e=(dd[:,1]-dd[:,0]).reshape(N,N);cell=np.clip(e/.012,0,1)**.5;save("Leather",cell*.10+fbm(8,2,9)*.05*(.5+.5*cell)+fbm(9,60,200)*.006,1)
