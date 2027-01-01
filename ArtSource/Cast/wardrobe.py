"""Who wears what. Colours are sRGB hex; lengths are metres at 1.80 m. Cut and build come first, colour last."""
from tailor import *
Y={"caucasian-male-young":1.}
def body(mus=0.,fat=0.,thin=0.,v=0.,wide=0.,narrow=0.,belly=0.,old=0.,hand=.1):
    m={"caucasian-male-young":1-old,"caucasian-male-old":old,"universal-male-young-maxmuscle-averageweight":mus,"universal-male-young-averagemuscle-maxweight":fat,"universal-male-young-averagemuscle-minweight":thin,
       "torso-vshape-incr":v,"torso-scale-horiz-incr":wide,"torso-scale-horiz-decr":narrow,"stomach-tone-decr":belly,"l-hand-scale-incr":hand,"r-hand-scale-incr":hand};return m
BOOT=dict(profile=[.100,.118,.120,.108,.078,.064,.054,.030],sole=.026,heel=True);SNEAK=dict(profile=[.074,.082,.080,.086,.072,.060,.050,.030],sole=.024);SHOE=dict(profile=[.070,.078,.074,.078,.062,.050,.042,.026],sole=.018,heel=True)
ZIPPED=([0,.25,.6,.85,1.],[.012,.024,.040,.056,.060]);SHIRT=([0,.55,.72,.9,1.],[.0008,.0008,.004,.020,.028])
STRAIGHT=[.088,.080,.075,.071,.076]
CAST={
"Ziad":dict(head="Ziad",beard=("#2a1e19",.9),s=1.0,sw=1.03,neck=1.04,mix=body(mus=.30,v=.25,hand=.15),
  top=dict(color="#5a1f1c",worn="#8f4a38",wear=.55,fabric=LEATHER,rough=.56,hem=.975,sleeve=1.87,ease=.018,ease_arm=.015,hang=.95,slack=.03,stiff=.5,rib="#2a1614",gather=.88,open=ZIPPED,lapel=.006,seed=3),
  collar=("stand","#4c1a18",LEATHER,.5,.040,.014),zip=1,under=("#24252a",COTTON,"crew",0),
  legs=dict(color="#2b3a52",worn="#6d83a0",fade=.75,fabric=DENIM,rough=.86,ease=.010,girth=STRAIGHT,slack=.03,belt="#3a2417",seed=5),
  shoes=dict(**BOOT,color="#4a2f1f",worn="#7d5a3e",fabric=LEATHER,rough=.55,solecolor="#17130f",laces=5),pockets="jacket"),
"Seif":dict(head="Seif",s=.985,sw=.97,neck=.98,mix=body(thin=.30,narrow=.12,hand=0.),
  top=dict(color="#a08b66",worn="#c4b18c",wear=.45,fabric=COTTON,rough=.88,hem=.895,sleeve=1.83,ease=.020,ease_arm=.016,hang=.97,slack=.03,open=ZIPPED,lapel=.008,seed=11,crease=.006),
  collar=("shirt","#8d7957",COTTON,.9,.050,.020),zip=1,under=("#3f4b3f",COTTON,"crew",.004),
  legs=dict(color="#2c2d30",worn="#4a4a4b",fade=.15,fabric=COTTON,rough=.90,ease=.010,girth=[.084,.074,.070,.068,.074],slack=.03,belt="#1d1a18",seed=15),
  shoes=dict(**SNEAK,color="#c9c4b8",worn="#9a9384",stripe="#2f4a72",fabric=NYLON,rough=.7,solecolor="#b8b1a2",laces=5,lace="#d8d4c8"),pockets="field"),
"Gomaa":dict(head="Gomaa",s=1.02,sw=1.08,neck=1.12,mix={**body(mus=.55,wide=.35,fat=.12,hand=.35),"buttocks-volume-incr":.9,"hip-scale-horiz-incr":.25},seat=1.45,
  top=dict(color="#4b6a86",worn="#7f9bb0",wear=.5,fabric=COTTON,rough=.90,hem=.990,sleeve=1.30,ease=.014,ease_arm=.014,slack=.03,open=SHIRT,lapel=.003,seed=21),
  collar=("shirt","#456179",COTTON,.9,.044,.014),buttons="#d8d2c4",roll="#54748f",under=("#c9c4bb",COTTON,"crew",.012),
  legs=dict(color="#262c36",worn="#414854",fade=.2,fabric=COTTON,rough=.88,ease=.012,girth=[.094,.086,.080,.076,.082],slack=.03,seed=25,belt="#3b2a1c",tucked=1,waist=1.030),
  shoes=dict(**BOOT,color="#2a211b",worn="#54463a",fabric=LEATHER,rough=.5,solecolor="#0f0e0d",laces=5,size=1.03),pockets="chest2"),
"Hesham":dict(head="Hesham",beard=("#6b4a3a",.35),s=1.0,sw=1.0,neck=1.0,mix=body(thin=.18,hand=.05),
  top=dict(color="#9a9c9b",worn="#b9bab7",wear=.3,fabric=COTTON,rough=.92,hem=.885,sleeve=1.90,ease=.017,ease_arm=.016,hang=.95,slack=.04,open=SHIRT,lapel=.003,seed=31,crease=.007,gather=.80),
  collar=("shirt","#2c3038",COTTON,.9,.040,.012),buttons="#4a4c50",cuff="#2c3038",
  legs=dict(color="#3a3a3c",worn="#525250",fade=.2,fabric=COTTON,rough=.92,ease=.012,girth=[.088,.080,.074,.072,.078],slack=.035,seed=35),
  shoes=dict(**SHOE,color="#2f2c2a",worn="#5b554d",fabric=LEATHER,rough=.6,solecolor="#141312",laces=0),pockets="chest1"),
"Essmat":dict(head="Essmat",s=.975,sw=1.0,neck=1.02,mix=body(fat=.22,hand=.05),
  top=dict(color="#34373c",worn="#55585c",wear=.3,fabric=KNIT,rough=.95,hem=.935,sleeve=1.965,ease=.022,ease_arm=.020,hang=.98,slack=.04,rib="#26282c",gather=.82,seed=41,crease=.008),
  collar=("hood","#303338",KNIT,.95),under=("#8a3b2e",COTTON,"crew",-.012),
  legs=dict(color="#27344a",worn="#5a6f8d",fade=.6,fabric=DENIM,rough=.86,ease=.014,girth=[.096,.090,.086,.083,.088],slack=.04,seed=45),
  shoes=dict(**SNEAK,color="#3a3d44",worn="#6c6f74",stripe="#b9b6ac",fabric=NYLON,rough=.72,solecolor="#a9a496",laces=5,lace="#c8c4b8"),pockets="kangaroo"),
"Fathallah":dict(head="Fathallah",beard=("#5d4033",.4),s=1.045,sw=1.03,neck=1.0,mix=body(mus=.2,thin=.15,v=.15,hand=.15),
  top=dict(color="#1f5358",worn="#3f7c80",wear=.35,fabric=NYLON,rough=.60,hem=.930,sleeve=1.965,ease=.018,ease_arm=.016,hang=.97,slack=.04,rib="#173b3f",gather=.84,open=([0,.3,.7,.9,1.],[.0015,.0015,.002,.022,.034]),lapel=.004,seed=51,stripe="#d3cdb9"),
  collar=("stand","#1b494d",NYLON,.5,.046,.010),zip=1,under=("#b9b2a2",COTTON,"crew",.004),
  legs=dict(color="#22252b",worn="#3a3d44",fabric=NYLON,rough=.66,ease=.015,girth=[.092,.086,.082,.080,.080],slack=.04,seed=55,stripe="#d3cdb9"),
  shoes=dict(**SNEAK,color="#8f9196",worn="#c0beb6",stripe="#a53a2c",fabric=NYLON,rough=.68,solecolor="#c4bfb2",laces=5,lace="#dedad0",size=1.03),pockets="side"),
"Wageeh":dict(head="Wageeh",beard=("#5d4033",.5),s=.99,sw=.96,neck=.95,mix=body(thin=.40,narrow=.18,hand=0.),
  top=dict(color="#a79c86",worn="#c5bca8",wear=.3,fabric=KNIT,rough=.94,hem=.925,sleeve=1.965,ease=.014,ease_arm=.011,hang=.92,slack=.03,rib="#8f846e",gather=.9,seed=61,crease=.0045,neckoff=-.022),
  collar=("crew","#8f846e",KNIT,.95),under=("#c8ccd0",COTTON,"shirt",.012),
  legs=dict(color="#3b3129",worn="#5a4d40",fabric=COTTON,rough=.88,ease=.009,girth=[.082,.072,.067,.065,.070],slack=.025,seed=65),
  shoes=dict(**SHOE,color="#3a2015",worn="#6b4630",fabric=LEATHER,rough=.38,solecolor="#150f0c",laces=4),pockets=None),
}
def complexion(name,h):
    """Hands and throat take their colour from the lit half of the scanned face, not from its shadowed average."""
    import look
    v,t,c,n=look.headpart(name,h,np.zeros(3));u=np.unique(t);v,c=v[u],c[u];e=h["eye"];m=(abs(v[:,0])<.050)&(v[:,1]>e[1]-.055)&(v[:,1]<e[1]+.055)&(v[:,2]>e[2]-.050);c=c[m];l=c@[.3,.6,.1];c=c[(l>np.quantile(l,.55))&(l<np.quantile(l,.92))]
    k=np.median(c,0);return k*{"Gomaa":.62,"Seif":.72}.get(name,.84)
def dress(name,dense=1,spec=None):
    sp=spec or CAST[name];B=Body(sp);h=B.r["head"];sk=sp.get("skin");sk=complexion(name,h) if sk is None else lin(sk)
    t=dict(sp["top"]);t["dense"]=dense;l=dict(sp["legs"]);l["dense"]=dense
    top(B,t)
    if sp.get("zip"): zipper(B,0,0)
    if sp.get("collar"): c=sp["collar"];collar(B,c[0],c[1],c[2],c[3],*c[4:])
    if sp.get("under"): u=sp["under"];undershirt(B,u[0],u[1],u[2],u[3])
    trousers(B,l);details(B,sp);skin(B,t["sleeve"],sk);shoes(B,sp["shoes"]);return B
def band(B,T0,T1,color,fabric,rough,puff,rows=6,na=44):
    """Ring of cloth around a sleeve: cuffs and rolled sleeves."""
    s=B.s;h,f,W,T=B.topmesh
    for S in "LR":
        G=B.G;a,b=G["Forearm"+S][1],G["Hand"+S][1];x=-1 if S=="L" else 1;di=unit(b-a);u=unit(np.cross(di,[0,0,1.]));w=np.cross(di,u);m=(T>min(T0,T1)-.12)&(h[:,0]*x>0);A=np.linspace(0,2*np.pi,na+1)[:-1];t=np.linspace(T0,T1,rows)
        q=h[m]-(a+(b-a)*(T[m]-1)[:,None]);ang=np.arctan2(q@w,q@u);rad=np.hypot(q@u,q@w);V=[]
        from scipy.spatial import cKDTree
        tr=cKDTree(np.stack([np.cos(ang)*.05,np.sin(ang)*.05,T[m]*.12],1));p=np.sin(np.linspace(0,np.pi,rows))**.6*puff
        for i in range(rows):
            d,j=tr.query(np.stack([np.cos(A)*.05,np.sin(A)*.05,np.full(na,min(t[i],T[m].max())*.12)],1),4);r=rad[j].mean(1);r=(np.roll(r,1)+2*r+np.roll(r,-1))/4+(p[i]-.0015)*s+.0012*np.sin(A*3+i);V.append(a+(b-a)*(t[i]-1)+(np.cos(A)*r)[:,None]*u+(np.sin(A)*r)[:,None]*w)
        V=np.stack(V,1).reshape(-1,3);f2=grid(na,rows,True);c=np.repeat(np.stack([a+(b-a)*(k-1) for k in t])[None],na,0).reshape(-1,3)
        if (vnorm(V,f2)*(V-c)).sum()<0: f2=f2[:,::-1]
        _,_,X=B.top.at(V);B.add(V,f2,X,lin(color)*(1+.10*noise(V,50,3))[:,None]*(1-.25*(np.tile(np.arange(rows),na)%(rows-1)==0))[:,None],fabric,rough,"cuff")
def details(B,sp):
    k=sp.get("pockets");o=sp["top"];t,f,r=o["color"],o["fabric"],o["rough"];c=lin(t);s=B.s
    if k=="jacket":
        for x in(-1,1):
            patch(B,(x*.118,1.105),.018,.125,c*.62,f,r,.0045,3,9,rot=x*-.30,name="welt");patch(B,(x*.112,1.325),.075,.012,c*.6,f,r,.004,7,3,name="chestzip")
    if k=="field":
        for x in(-1,1):
            patch(B,(x*.108,1.285),.105,.115,c*.93,f,r,.005,9,9);patch(B,(x*.108,1.338),.112,.038,c*.84,f,r,.009,9,4)
            patch(B,(x*.118,1.020),.125,.145,c*.93,f,r,.006,9,9);patch(B,(x*.118,1.085),.132,.042,c*.84,f,r,.010,9,4)
    if k in("chest2","chest1"):
        for x in((-1,1) if k=="chest2" else (-1,)):
            patch(B,(x*.098,1.285),.098,.112,c*.95,f,r,.0035,8,8);patch(B,(x*.098,1.338),.102,.030,c*.86,f,r,.006,8,4)
    if k=="kangaroo": patch(B,(0,1.045),.27,.145,c*.92,f,r,.007,15,9,shape=lambda u,v,x,y:(x*(1-.16*np.clip(v,0,1)),y))
    if k=="side":
        for x in(-1,1): patch(B,(x*.125,1.080),.012,.135,lin("#d3cdb9")*.55,f,r,.004,3,9,rot=x*-.25)
    if sp.get("buttons"):
        for y in np.arange(1.055 if sp["legs"].get("tucked") else o["hem"]+.05,1.36,.075): patch(B,(.0045,y),.011,.011,sp["buttons"],RUBBER,.4,.0065,4,4,shape=lambda u,v,x,y_:(x*np.sqrt(1-v*v*.5),y_*np.sqrt(1-u*u*.5)))
    if sp.get("cuff"): band(B,o["sleeve"]-.17,o["sleeve"]+.035,sp["cuff"],f,.9,.0065)
    if sp.get("roll"): band(B,o["sleeve"]-.19,o["sleeve"]+.015,sp["roll"],f,.9,.011,8)
