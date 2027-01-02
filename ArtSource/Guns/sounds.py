"""Cuts and masters the firearm sounds.   python sounds.py <folder with the two unpacked CC0 libraries>
Shots come from real recordings (The Free Firearm Sound Library), bullets on a body from "37 hits/punches"; both CC0, see SOUNDS.md.
Outdoor recordings are almost only a click, so each shot gets what a street adds: limiting, low body, the slap off the facades and a tail.
Small mechanical and surface sounds are modelled here. Everything is deterministic, mono, 44.1 kHz, 16 bit."""
import sys,os,wave,zlib,numpy as np
from scipy.signal import butter,sosfilt,resample_poly,fftconvolve
SR=44100;HERE=os.path.dirname(os.path.abspath(__file__));OUT=os.path.normpath(HERE+"/../../Assets/ActionUnit/Resources/Film/Shots")
def rng(n): return np.random.default_rng(zlib.crc32(n.encode()))
def db(x): return 10**(x/20)
def flt(x,lo=None,hi=None,o=2):
    if lo: x=sosfilt(butter(o,lo,"highpass",fs=SR,output="sos"),x)
    if hi: x=sosfilt(butter(o,hi,"lowpass",fs=SR,output="sos"),x)
    return x
def t(n): return np.arange(int(n*SR))/SR
def put(a,b,at,g=1.):
    i=int(at*SR);n=min(len(b),len(a)-i)
    if n>0: a[i:i+n]+=b[:n]*g
    return a
def fade(x,out=.02,inn=.0004): n=int(out*SR);x=x.copy();x[-n:]*=np.linspace(1,0,n)**2;k=int(inn*SR);x[:k]*=np.linspace(0,1,k);return x
def save(name,x,peak=.93):
    x=x/np.abs(x).max()*peak;w=wave.open(f"{OUT}/{name}.wav","wb");w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes((x*32767).astype("<i2").tobytes());w.close();print(f"{name:12s} {len(x)/SR:.2f}s rms {20*np.log10(np.sqrt((x[:int(.25*SR)]**2).mean())):.1f} dB")
def wav(p):
    w=wave.open(p);c,b,r=w.getnchannels(),w.getsampwidth(),w.getframerate();d=w.readframes(w.getnframes());a=np.frombuffer(d,np.uint8).reshape(-1,3).astype(np.int32);x=(a[:,0]|a[:,1]<<8|a[:,2]<<16);x=np.where(x>=1<<23,x-(1<<24),x)/8388608.
    return x.reshape(-1,c).mean(1),r
def street(name,n=1.5,rt=.34,bright=3600):
    """Impulse of a narrow street: a few facade slaps, then a darkening tail."""
    g=rng("street"+name);h=np.zeros(int(n*SR))
    for d,a in((.021,.32),(.047,.25),(.083,.22),(.131,.15),(.192,.11),(.270,.07)): k=flt(g.normal(size=int(.012*SR))*np.exp(-t(.012)/.003),300,bright*(1-d*1.6));put(h,k,d*g.uniform(.93,1.07),a*.35)
    q=t(n);tail=g.normal(size=len(q));h+=(flt(tail,90,900)*np.exp(-q/rt)*.030+flt(tail,700,bright)*np.exp(-q/(rt*.45))*.016)*np.clip(q/.05,0,1);return h
def shot(name,src,at,drive,thump,f0,length,tail,bright):
    x,r=wav(src);k=int(at*r);s=x[max(0,k-int(.03*r)):k+int(.05*r)];a=np.abs(s);k=max(0,k-int(.03*r))+int(np.argmax(a>.10*a.max()))-int(.0006*r);s=x[k:k+int(length*r)]
    from math import gcd
    g=gcd(SR,r);s=resample_poly(s,SR//g,r//g);s=s/np.abs(s).max();n=int(length*SR);s=np.pad(s,(0,max(0,n-len(s))))[:n];q=t(length)
    dry=np.tanh(s*db(drive));dry=.62*dry+.55*flt(dry,None,1800)                                   # the crack, held back so the body is heard
    f=f0*(1+1.9*np.exp(-q/.012));low=np.sin(2*np.pi*np.cumsum(f)/SR)*np.exp(-q/.055)*np.clip(q/.0015,0,1)
    gas=flt(rng(name).normal(size=n),140,bright)*np.exp(-q/.040)*np.clip(q/.0008,0,1);m=dry+low*thump+gas*.30
    wet=fftconvolve(m,street(name,length,tail,bright))[:n];wet*=.30*np.abs(m).max()/np.abs(wet).max();m*=np.exp(-q/.085)*.75+.25;y=np.tanh((m+wet)*.95);save(name,fade(flt(y,32,15000),.25))
def modal(f,d,a,n,name=None,spread=0):
    q=t(n);g=rng(name or "m");return sum(A*np.sin(2*np.pi*F*(1+g.uniform(-spread,spread))*q+g.uniform(0,6.28))*np.exp(-q/D) for F,D,A in zip(f,d,a))
def click(name,n,lo,hi,d): return flt(rng(name).normal(size=int(n*SR)),lo,hi)*np.exp(-t(n)/d)
def metal(name,w=1.,bright=1.): g=rng(name);f=np.array([820,1370,2240,3180,4470,6100])*w*g.uniform(.94,1.06,6);return modal(f,np.array([.020,.016,.011,.008,.005,.004]),np.array([.5,.7,.9,.7,.5,.35])*bright**np.arange(6),.14,name)+click(name+"c",.14,900,9000,.0035)*1.1
def mech(name,length,ev):
    x=np.zeros(int(length*SR))
    for at,g,w,b in ev: put(x,metal(f"{name}{at}",w,b),at,g)
    return x
def scrape(name,n,lo,hi): q=t(n);return flt(rng(name).normal(size=len(q)),lo,hi)*np.sin(np.pi*q/n)**.7*(1+.5*np.sign(np.sin(2*np.pi*95*q)))
def main(src):
    os.makedirs(OUT,exist_ok=True);G=src+"/guns/Prepared SFX Library/"
    for i,(f,a) in enumerate([("1911/A_42P.wav",.94),("1911/A_42P.wav",5.0),("Walther PPQ/X_39P.wav",6.44)]): shot(f"Pistol_{i}",G+f,a,13,.75,92,1.25,.26,4200)
    for i,a in enumerate((.61,3.25,6.02)): shot(f"Carbine_{i}",G+"AK-47/C_28P.wav",a,15,.95,74,1.5,.36,3800)
    for i,(f,a) in enumerate([("Mossberg/N_30P.wav",1.70),("Mossberg/N_30P.wav",4.96)]): shot(f"Pump_{i}",G+f,a,16,1.25,56,1.8,.42,3200)
    # bullet on a body: the recorded blow, a low thud and a short dull slap of cloth. No gore.
    for i,(h,p) in enumerate([("hit14",.86),("hit27",.90),("hit30",.84),("hit26",.92)]):
        d=np.load(f"{src}/hitwav/{h}.npy");r=int(d[-1]);d=d[:-1];k=int(np.abs(d).argmax());k=max(0,k-int(.006*r));d=d[k:k+int(.36*r)];n=int(len(d)/p);d=np.interp(np.linspace(0,len(d)-1,n),np.arange(len(d)),d);d=d/np.abs(d).max();q=t(.42);y=np.zeros(len(q));put(y,np.tanh(flt(d,45,5200)*2.2),0,.8)
        y+=np.sin(2*np.pi*(68+60*np.exp(-q/.01))*q)*np.exp(-q/.045)*.75;y+=flt(rng(f"cloth{i}").normal(size=len(q)),500,2600)*np.exp(-q/.014)*.55;save(f"Body_{i}",fade(np.tanh(y*1.3),.12))
    for i in range(3):   # masonry: crack, chips, falling grit
        g=rng(f"stone{i}");y=np.zeros(int(.6*SR));put(y,click(f"s{i}",.2,500,7500,.008),0,1.3);put(y,np.sin(2*np.pi*(150+120*np.exp(-t(.15)/.008))*t(.15))*np.exp(-t(.15)/.022),0,.8);[put(y,click(f"s{i}{j}",.03,1800,9000,.0025),g.uniform(.03,.5)**1.1,g.uniform(.04,.22)) for j in range(22)];save(f"Asphalt_{i}",fade(y,.1),.85)
    for i in range(2):   # sheet steel
        w=(1,.82)[i];y=modal(np.array([310,742,1290,2050,3120,4630])*w,[.13,.10,.075,.05,.03,.02],[.5,.8,.8,.6,.5,.3],.55,f"steel{i}",.02)+np.pad(click(f"st{i}",.1,1200,11000,.004),(0,int(.55*SR)-int(.1*SR)))*1.6;save(f"Steel_{i}",fade(y,.1),.85)
    for i in range(2): y=modal(np.array([190,410,690,1130])*(1,.88)[i],[.035,.026,.018,.010],[1,.8,.6,.4],.35,f"wood{i}",.03)+np.pad(click(f"w{i}",.12,700,5200,.007),(0,int(.35*SR)-int(.12*SR)))*1.2;save(f"Wood_{i}",fade(y,.08),.85)
    q=t(.75)
    for i in range(2): g=rng(f"ric{i}");f=(2900,2350)[i]*np.exp(-q*1.35)+60*np.sin(2*np.pi*23*q);y=(np.sin(2*np.pi*np.cumsum(f)/SR)*.6+flt(g.normal(size=len(q)),1400,5200)*.5)*np.exp(-q/.19)*np.clip(q/.004,0,1);save(f"Ring_{i}",fade(y,.2),.7)
    q=t(.30)            # a bullet going past: small crack and a falling hiss
    for i in range(2): g=rng(f"whiz{i}");c=.07;b=np.exp(-((q-c)/.030)**2);n=g.normal(size=len(q));y=flt(n,2200,8200)*b*.8+flt(n,700,2200)*np.exp(-((q-c-.03)/.045)**2)*.55;put(y,click(f"wc{i}",.02,2500,14000,.0012),c-.004,2.0);save(f"Whiz_{i}",fade(y,.06),.75)
    for i in range(3):   # brass on the street, three bounces
        y=np.zeros(int(.62*SR));at,a=.0,1.;f=(4150,3820,4480)[i]
        for j,dt in enumerate((0,.13,.085,.05,.03)): at+=dt;put(y,modal([f,f*1.52,f*2.31],[.055,.035,.018],[1,.6,.35],.3,f"c{i}{j}",.012)+np.pad(click(f"cc{i}{j}",.02,3000,12000,.0015),(0,int(.3*SR)-int(.02*SR)))*.7,at,a);a*=.52
        save(f"Case_{i}",fade(y,.1),.6)
    for i in range(2): y=np.zeros(int(.40*SR));[put(y,modal([620*(1+.1*i),1180,2050],[.018,.012,.010],[1,.7,.35],.12,f"h{i}{j}",.03)+click(f"hc{i}{j}",.12,800,5000,.004)*.5,a,g) for j,(a,g) in enumerate(((0,1),(.11,.45),(.18,.2)))];save(f"Shell_{i}",fade(y,.08),.6)
    save("Bolt_0",fade(mech("bolt",.34,((0,.55,1.1,.9),(.012,.35,1.5,1),(.105,1,.9,.95),(.118,.45,1.35,1))),.06),.8)
    y=mech("rack",.48,((.0,.6,.62,.85),(.022,.3,.95,.9),(.115,.75,.58,.85),(.255,1,.60,.9),(.272,.5,.9,.95)));put(y,scrape("r1",.10,500,3800),.015,.22);put(y,scrape("r2",.12,500,3800),.14,.25);save("Rack_0",fade(y,.08),.85)
    y=mech("magout",.30,((0,.5,1.3,1),(.05,.35,.8,.8)));put(y,scrape("m1",.16,600,4200),.05,.28);save("MagOut_0",fade(y,.06),.7)
    y=mech("magin",.34,((.11,1,.75,.8),(.122,.5,1.25,.95)));put(y,scrape("m2",.10,600,4200),.01,.25);put(y,np.sin(2*np.pi*140*t(.06))*np.exp(-t(.06)/.015),.11,.6);save("MagIn_0",fade(y,.06),.8)
    y=mech("shellin",.22,((.045,.8,.85,.8),(.06,.4,1.3,.9)));put(y,scrape("m3",.06,500,3000),0,.3);save("ShellIn_0",fade(y,.05),.7);save("Dry_0",fade(mech("dry",.12,((0,1,1.45,1),(.006,.4,2,1))),.03),.55)
if __name__=="__main__": main(sys.argv[1])
