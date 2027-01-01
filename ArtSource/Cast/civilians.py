"""Six El Marsa archetypes, the guard, and a light kit for faces. Civilians share one rig, so height is fixed here."""
from wardrobe import *
S0=.99
def civ(**k): k.setdefault("s",S0);k.setdefault("head","-");k.setdefault("neckcolor",None);d=k;d["neckcolor"]=lin(d["skin"]);return d
GAL=dict(color="#8d8876",worn="#a8a390")
CIV={
"MillWorker":civ(skin="#b07a55",sw=1.02,mix=body(mus=.2),top=dict(color="#4a5c6c",worn="#74899a",wear=.45,fabric=COTTON,rough=.9,hem=.885,sleeve=1.93,ease=.017,ease_arm=.016,hang=.96,slack=.03,open=SHIRT,seed=71),collar=("shirt","#3f4f5d",COTTON,.9,.042,.013),buttons="#2b3138",pockets="chest2",
  legs=dict(color="#3a4650",worn="#586670",fade=.3,fabric=COTTON,rough=.9,ease=.012,girth=STRAIGHT,slack=.03),shoes=dict(**BOOT,color="#33281f",fabric=LEATHER,rough=.6,solecolor="#111111",laces=0)),
"MarketVendor":civ(skin="#9c6a46",sw=1.,mix=body(fat=.45,belly=.5),top=dict(color="#b5ad9a",worn="#cdc6b4",fabric=COTTON,rough=.92,hem=.90,sleeve=1.32,ease=.013,ease_arm=.014,hang=.97,slack=.03,open=SHIRT,seed=72),collar=("shirt","#a69e8b",COTTON,.9,.040,.012),roll="#c0b8a5",vest=("#6d4a2b",.90),
  legs=dict(color="#39342e",fabric=COTTON,rough=.9,ease=.012,girth=STRAIGHT,slack=.03),shoes=dict(**SHOE,color="#4b3424",fabric=LEATHER,rough=.6,solecolor="#1a1410",laces=0),pockets=None),
"Commuter":civ(skin="#b98763",sw=.97,mix=body(thin=.25),top=dict(color="#4b5039",worn="#6e7356",wear=.35,fabric=NYLON,rough=.6,hem=.935,sleeve=1.96,ease=.017,ease_arm=.015,hang=.97,slack=.03,rib="#383c2b",gather=.85,open=ZIPPED,seed=73),collar=("stand","#42472f",NYLON,.6,.040,.012),zip=1,under=("#a9a18f",COTTON,"crew",.004),pockets="side",
  legs=dict(color="#34343a",fabric=COTTON,rough=.88,ease=.010,girth=[.084,.074,.070,.068,.073],slack=.025),shoes=dict(**SHOE,color="#1f1b19",fabric=LEATHER,rough=.42,solecolor="#111111",laces=0)),
"MicrobusDriver":civ(skin="#a1704c",sw=1.04,mix=body(fat=.30,belly=.3,mus=.15),top=dict(color="#6e3329",worn="#95594b",wear=.4,fabric=COTTON,rough=.9,hem=.90,sleeve=1.10,ease=.016,ease_arm=.020,hang=.97,slack=.02,open=SHIRT,seed=74),collar=("shirt","#5f2b22",COTTON,.9,.046,.016),buttons="#c9b9a0",pockets="chest1",under=("#cdc8bd",COTTON,"crew",.008),
  legs=dict(color="#2d3038",fabric=COTTON,rough=.88,ease=.012,girth=STRAIGHT,slack=.03),shoes=dict(**SHOE,color="#3b2a1e",fabric=LEATHER,rough=.5,solecolor="#111111",laces=0)),
"DockLoader":civ(skin="#8c5d3e",sw=1.08,mix=body(mus=.65,wide=.3,hand=.35),top=dict(color="#6c6a60",worn="#8a887c",fabric=KNIT,rough=.95,hem=.93,sleeve=1.55,ease=.011,ease_arm=.010,hang=.94,slack=.02,seed=75),collar=("crew","#5a584f",KNIT,.95),vest=("#27354a",.93),
  legs=dict(color="#4b4436",worn="#6b6250",fade=.3,fabric=COTTON,rough=.92,ease=.015,girth=[.096,.090,.086,.084,.090],slack=.035),shoes=dict(**BOOT,color="#57412b",fabric=LEATHER,rough=.7,solecolor="#1a1510",laces=0),pockets=None),
"ElderResident":civ(skin="#ab7d5b",sw=.95,mix=body(old=.7,thin=.1,belly=.3),top=dict(color="#6b5b47",worn="#85745e",fabric=KNIT,rough=.95,hem=.865,sleeve=1.95,ease=.021,ease_arm=.018,hang=.99,slack=.03,open=([0,.25,.6,.85,1.],[.018,.022,.030,.044,.050]),lapel=.006,seed=76),collar=("shirt","#5c4d3b",KNIT,.95,.052,.018),under=("#c2bba9",COTTON,"crew",.004),
  legs=dict(color="#3a352f",fabric=COTTON,rough=.9,ease=.013,girth=[.090,.084,.080,.078,.084],slack=.035),shoes=dict(**SHOE,color="#2b211a",fabric=LEATHER,rough=.55,solecolor="#111111",laces=0),pockets=None),
"Guard":civ(skin="#a87451",s=1.01,sw=1.05,mix=body(mus=.4,fat=.1),top=dict(color="#27364a",worn="#465a72",wear=.35,fabric=COTTON,rough=.85,hem=.985,sleeve=1.93,ease=.014,ease_arm=.014,hang=.94,slack=.025,open=SHIRT,seed=77),collar=("shirt","#213043",COTTON,.88,.040,.012),buttons="#b59a4f",pockets="chest2",guard=1,
  legs=dict(color="#1f2a39",fabric=COTTON,rough=.86,ease=.012,girth=STRAIGHT,slack=.03,belt="#15120f"),shoes=dict(**BOOT,color="#15130f",fabric=LEATHER,rough=.35,solecolor="#0b0b0b",laces=0)),
}
