"""Draws the small effect pictures: muzzle flash, smoke puff, bullet mark.   python fx.py"""
import os,numpy as np
from PIL import Image
OUT=os.path.normpath(os.path.dirname(os.path.abspath(__file__))+"/../../Assets/ActionUnit/Guns/FX");os.makedirs(OUT,exist_ok=True);R=np.random.default_rng(7)
def noise(n,cells,oct=5):
    o=np.zeros((n,n));a=1
    for k in range(oct):
        c=cells*2**k;g=R.random((c,c));im=Image.fromarray((np.pad(g,1,mode="wrap")*255).astype("u1")).resize((int(n*(c+2)/c),)*2,Image.BICUBIC);d=int(n/c);o+=np.asarray(im)[d:d+n,d:d+n]/255*a;a*=.55
    return (o-o.min())/(o.max()-o.min())
def grid(n): v=(np.arange(n)+.5)/n*2-1;x,y=np.meshgrid(v,v);return x,y,np.hypot(x,y),np.arctan2(y,x)
def sm(a,b,x): t=np.clip((x-a)/(b-a),0,1);return t*t*(3-2*t)
def save(n,rgb,a): Image.fromarray((np.dstack([rgb,a]).clip(0,1)*255).astype("u1"),"RGBA").save(f"{OUT}/{n}.png")
n=256;x,y,r,a=grid(n);q=noise(n,5)
spikes=sum(w*np.exp(-((np.angle(np.exp(1j*(a-c))))/s)**2) for c,w,s in((.1,.85,.16),(1.35,.62,.13),(2.5,.9,.17),(3.7,.66,.14),(5.0,.8,.15),(4.35,.4,.10),(.75,.42,.09)))
reach=.26+.60*spikes;g=np.clip(1-r/(reach*(.72+.5*q)),0,1)**1.25*sm(1,.86,r);core=np.exp(-(r/.20)**2);I=np.clip(g*1.1+core,0,1.4)
save("Flash",np.dstack([np.clip(I*1.5,0,1),np.clip(I**1.25*1.05,0,1),np.clip(I**2.3*.72,0,1)]),np.clip(I,0,1))
q=noise(n,3,6);d=sm(.98,.15,r+(q-.5)*.75)*(.45+.55*noise(n,6))*sm(1,.85,r);save("Puff",np.ones((n,n,3)),d)
m=128;x,y,r,a=grid(m);q=noise(m,6);rr=r+(q-.5)*.22;hole=sm(.20,.14,rr);chip=sm(.62,.34,r+(q-.5)*.55);crack=np.clip(sum(np.exp(-((np.angle(np.exp(1j*(a-c+.5*(q-.5)))))*r/.025)**2)*sm(.95,.3,r) for c in(.4,1.7,2.9,4.1,5.3)),0,1)*.5
c=np.dstack([.62-.10*q,.58-.10*q,.53-.10*q])*(1-hole[...,None])*(1-.35*sm(.34,.20,rr)[...,None])+np.array([.03,.028,.025])*hole[...,None];c*=(1-.5*crack*(1-chip))[...,None];save("Mark",c,np.clip(np.maximum(chip*.85,hole)+crack*.35*(1-chip),0,1))
