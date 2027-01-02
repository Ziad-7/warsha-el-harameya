"""The three firearms, their rounds and cases.   blender -b -P guns.py -- [Nile9 KiteC Port12 Rounds]
X right, Y towards the muzzle, Z up, metres, origin where the game holds the weapon. Shapes follow public photographs of the types an
Egyptian crew would meet in 2006 (a 9 mm service pistol, a wooden-stocked carbine, a pump shotgun); all markings are invented."""
import sys,os,math;HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE,os.path.join(HERE,"..","Vehicles"),os.path.join(HERE,"..","Cast","blender")]
import cars;from cars import *;HERE=os.path.dirname(os.path.abspath(__file__))
OUT=os.path.normpath(HERE+"/../../Assets/ActionUnit/Guns");cars.OUT=OUT;PIC=os.environ.get("CAST_PICTURES",HERE+"/pictures");PARTS_=["Body","Action","Magazine","Trigger","Case9","Case762","Shell12","Bullet"]
def T(o,part): o["part"]=PARTS_.index(part);return o
def plate(name,poly,t,mat,part="Body",x=0,b=.0012,seg=3,r=0,rot=None):
    """Silhouette in (y,z), thickness t, real bevelled edges."""
    o=prism(name,poly,"x",x-t/2,x+t/2,r);o.data.materials.append(mat);bevel(o,b,seg,28);return T(o,part)
def tube(name,r,y0,y1,z,mat,part="Body",x=0,n=32,b=.0006,r2=None): return T(cyl(name,r,y1-y0,mat,(x,(y0+y1)/2,z),(-math.pi/2,0,0),n,b,r2),part)
def bore(name,prof,z,mat,part="Body",n=32): return T(lathe(name,[(a,c) for a,c in prof],mat,n,(0,0,z),(-math.pi/2,0,0)),part)   # (radius, y)
def bx(name,size,mat,loc,part="Body",rot=(0,0,0),b=.0006,seg=2): return T(box(name,size,mat,loc,rot,b,seg),part)
def pin(name,r,w,mat,y,z,part="Body",slot=True):
    T(cyl(name,r,w,mat,(0,y,z),(0,math.pi/2,0),20,.0005),part)
    if slot: [bx("Slot",(.0006,r*1.5,.0007),DK,(s*(w/2+.0001),y,z),part,(.6,0,0),0) for s in(-1,1)]
def sw(name,path,prof,mat,part="Body",closed=False,up=(1,0,0)): return T(sweep(name,path,prof,mat,closed,up),part)
def mats():
    global BL,DK,WD,GR,ST,BR,RD,PL
    BL=material("Blued","#16181c","#70747a",.36,.85,.42,1800,.55,.24);DK=material("Hole","#050506","#0a0a0b",.9,0,0,300,.3);WD=material("Walnut","#4a2413","#8a5530",.42,0,.30,110,.65,.5);GR=material("Grip","#151413","#3a3632",.62,0,.35,900,.6);ST=material("Steel","#8b8e92","#d4d6d8",.28,.95,.3,1400,.5,.2);BR=material("Brass","#a87a35","#d9b56a",.26,.95,.3,1200,.5,.2);RD=material("ShellRed","#8a1c16","#b04a3a",.45,0,.2,500,.4);PL=material("Park","#22252a","#5c6066",.55,.6,.40,1500,.6,.4)
def arc(cy,cz,r,a0,a1,n=10): return [(cy+r*math.cos(math.radians(a)),cz+r*math.sin(math.radians(a))) for a in np.linspace(a0,a1,n)]
def nile9():
    z=.0265
    # frame: dust cover, guard, raked grip frame with a rounded backstrap
    plate("Frame",[(.071,.010),(.072,.0185),(-.066,.0185),(-.080,.0150),(-.086,.0085),(-.079,.0015),(-.076,-.012),(-.081,-.040),(-.093,-.083),(-.096,-.094),(-.046,-.094),(-.037,-.062),(-.030,-.026),(-.022,-.0055),(.010,-.0015),(.036,-.0010),(.040,.004)],.0205,BL,b=.0022,seg=4)
    sw("Guard",[(0,y,q) for y,q in [(-.029,-.010)]+[(-.027,-.021)]+arc(-.003,-.019,.0215,205,360,16)+[(.0195,-.008),(.022,.002)]],rect(.0105,.0032,.5),BL)
    T(sweep("Trig",[(0,-.0045,.001),(0,-.0025,-.008),(0,-.0035,-.016),(0,-.0075,-.0225)],rect(.0070,.0048,.45),BL,False,(1,0,0)),"Trigger")
    for s in(-1,1):        # moulded grips with vertical flutes, screw and medallion
        P=[(-.0335,-.012),(-.0705,-.012),(-.0740,-.038),(-.0845,-.080),(-.0865,-.089),(-.0520,-.089),(-.0435,-.060),(-.0370,-.030)];plate("Grip",P,.0060,GR,x=s*.0122,b=.0022,seg=4)
        for i in range(11):
            q=.0385+.0030*i;y0=-q-.000;sw("Flute",[(s*.0156,y0-.0005,-.021),(s*.0158,y0-.004,-.046),(s*.0156,y0-.0135,-.080)],disc(.00105,6),GR,up=(s,0,0))
        T(cyl("Screw",.0036,.0016,BL,(s*.0156,-.0560,-.0165),(0,math.pi/2,0),18,.0004),"Body");bx("ScrewSlot",(.0006,.0052,.0008),DK,(s*.0165,-.0560,-.0165),rot=(.5,0,0),b=0)
    plate("SlideStop",[(-.006,.0115),(-.036,.0120),(-.040,.0165),(-.046,.0170),(-.046,.0120),(-.038,.0080),(-.006,.0075)],.0024,BL,x=-.0117,b=.0006);pin("StopPin",.0032,.0245,BL,.002,.0095);T(cyl("Safety",.0038,.027,BL,(0,-.0690,-.0035),(0,math.pi/2,0),18,.0006),"Body")
    # open-topped slide: two rails, a front band, a solid breech; the barrel shows between them
    prof=[(.0112,.0155),(.0112,.0300),(.0095,.0365),(.0078,.0385)];
    o=prism("Slide",[(-.0112,.0190),(-.0112,.0300),(-.0102,.0352),(-.0064,.0392),(0,.0402),(.0064,.0392),(.0102,.0352),(.0112,.0300),(.0112,.0190)],"y",-.0845,.1005,0);o.data.materials.append(BL)
    c=cyl("C",.0079,.20,DK,(0,.078,z),(math.pi/2,0,0),28,0);c2=box("Top",(.0160,.100,.030),DK,(0,.028,.0450),(0,0,0),.004,3);c3=box("Under",(.0165,.110,.020),DK,(0,.040,.0170),(0,0,0),0);apply(c2);boolean(o,[c,c2,c3]);kill(c,c2,c3);bevel(o,.0005,2,28);T(o,"Action")
    for i in range(10):
        for s in(-1,1): bx("Serr",(.0014,.0011,.0135),BL,(s*.0113,-.0560-.0026*i,.0265),"Action",(-.22,0,0),b=.0003,seg=1)
    bx("RearSight",(.0150,.0070,.0052),BL,(0,-.0760,.0425),"Action",b=.0008);bx("Notch",(.0032,.0074,.0034),DK,(0,-.0760,.0440),"Action",b=0);plate("FrontSight",[(.0865,.0385),(.0985,.0385),(.0955,.0448),(.0900,.0452)],.0026,BL,"Action",b=.0004);bx("Dot",(.0012,.0008,.0012),ST,(0,.0898,.0438),"Action",b=0);bx("Extractor",(.0010,.026,.0030),ST,(.0112,-.036,.0315),"Action",b=.0003)
    bore("Barrel",[(.0046,.1215),(.0066,.1222),(.0074,.1205),(.0075,.020),(.0092,.018),(.0092,-.020),(0,-.021)],z,ST);bore("Bore",[(.0045,.1213),(.0045,.095),(0,.094)],z,DK);tube("Recoil",.0042,-.005,.0785,.0135,BL);tube("RecoilHead",.0052,.0715,.0760,.0135,BL)
    plate("Hammer",[(-.0800,.0165),(-.0850,.0300),(-.0915,.0365),(-.0985,.0340),(-.0975,.0290),(-.0900,.0235),(-.0880,.0130)],.0078,BL,b=.0010);T(cyl("HamHole",.0021,.0082,DK,(0,-.0935,.0322),(0,math.pi/2,0),14,0),"Body");plate("Beaver",[(-.076,.0125),(-.0900,.0140),(-.0945,.0105),(-.0850,.0040),(-.077,.002)],.0150,BL,b=.0020,seg=3)
    plate("MagBase",[(-.0365,-.0935),(-.0360,-.0985),(-.0400,-.1030),(-.0470,-.0995),(-.0985,-.0995),(-.0985,-.0935)],.0225,BL,"Magazine",b=.0014);plate("MagBody",[(-.046,-.093),(-.086,-.093),(-.070,-.010),(-.034,-.010)],.0150,PL,"Magazine",b=.0010);pin("LanyardPin",.0016,.0235,ST,-.0910,-.0870,slot=False)
def kitec():
    z=.0285
    plate("Receiver",[(.098,-.006),(.098,.020),(-.110,.020),(-.124,.010),(-.124,-.014),(-.060,-.014),(.020,-.014),(.074,-.014)],.0310,PL,b=.0014)
    o=prism("Cover",[(-.0150,.0195),(-.0155,.0330),(-.0125,.0420),(-.0060,.0465),(0,.0475),(.0060,.0465),(.0125,.0420),(.0155,.0330),(.0150,.0195)],"y",-.122,.078,0);o.data.materials.append(BL);bevel(o,.0010,3,30);T(o,"Body");[sw("CoverRib",[(x_,y,q+.0002) for x_,q in((-.0152,.0340),(-.0125,.0420),(-.0060,.0465),(0,.0475),(.0060,.0465),(.0125,.0420),(.0152,.0340))],rect(.0046,.0018,.45),BL,up=(0,1,0)) for y in(-.100,-.062,-.024,.014)]
    bx("Port",(.0016,.062,.0125),DK,(.0154,.026,.0335),b=.0006);bx("Bolt",(.0030,.058,.0095),ST,(.0152,.026,.0335),"Action",b=.0012);sw("Charge",[(.0150,.050,.0335),(.0250,.051,.0340),(.0365,.050,.0370)],disc(.0042,10),BL,"Action",up=(0,1,0));plate("Selector",[(-.055,.010),(-.050,.0135),(.030,.0180),(.032,.0140),(-.045,.0020)],.0024,BL,x=.0168,b=.0006);T(cyl("SelPiv",.0050,.004,BL,(.0170,-.052,.008),(0,math.pi/2,0),18,.0006),"Body")
    [pin("Pin",.0024,.0318,ST,y,q) for y,q in((-.018,-.002),(.004,-.004),(-.090,.004),(.088,.004))];[T(cyl("Rivet",.0028,.0325,PL,(0,y,q),(0,math.pi/2,0),14,.0010),"Body") for y,q in((.078,-.008),(.090,.014),(-.112,-.006),(-.112,.014))]
    sw("Guard",[(0,y,q) for y,q in [(-.052,-.014),(-.053,-.026)]+arc(-.031,-.027,.0215,180,350,12)+[(.004,-.022),(.016,-.0145)]],rect(.0125,.0026,.4),PL);T(sweep("Trig",[(0,-.022,-.010),(0,-.019,-.020),(0,-.021,-.030),(0,-.027,-.037)],rect(.0062,.0045,.45),ST,False,(1,0,0)),"Trigger");plate("MagCatch",[(.018,-.014),(.026,-.014),(.022,-.036),(.016,-.038)],.0100,BL,b=.0010)
    plate("PGrip",[(-.040,-.013),(-.070,-.013),(-.074,-.030),(-.092,-.092),(-.088,-.101),(-.058,-.101),(-.053,-.092),(-.046,-.045)],.0270,GR,b=.0060,seg=5);[sw("Chk",[(s*.0138,-.0545-.0047*i,-.034),(s*.0138,-.0610-.0047*i,-.080)],disc(.0009,6),GR,up=(s,0,0)) for s in(-1,1) for i in range(5)]
    # curved 30-round magazine, ribbed
    L=[];R=[]
    for t in np.linspace(0,1,12): a=math.radians(-90+34*t);cy,cz=.265,-.014;q=.0;y=.0505+.006*t+.062*t*t;zz=-.010-.158*t;L.append((y-.0270,zz-.004*t));R.append((y+.0290,zz+.020*t))
    plate("Mag",L+R[::-1],.0235,PL,"Magazine",b=.0016);[sw("MagRib",[(s*.0120,L[i][0]*(1-k)+R[i][0]*k,L[i][1]*(1-k)+R[i][1]*k) for i in range(1,11)],rect(.0046,.0018,.5),PL,"Magazine",up=(s,0,0)) for s in(-1,1) for k in(.24,.50,.76)];plate("MagFoot",[(L[-1][0]-.002,L[-1][1]+.002),(R[-1][0]+.002,R[-1][1]+.002),(R[-1][0]+.001,R[-1][1]-.004),(L[-1][0]-.002,L[-1][1]-.004)],.0262,BL,"Magazine",b=.0010)
    # wood: lower and upper hand guard with vents, and the shoulder stock
    def wood(prof,ys,part="Body"):
        rows=[]
        for y,w,h,cz in ys: rows.append([(w*math.copysign(abs(math.cos(a))**prof,math.cos(a)),y,cz+h*math.copysign(abs(math.sin(a))**prof,math.sin(a))) for a in np.linspace(0,TAU,29)[:-1]])
        o=grid_obj("Wood",np.array(rows),WD,True);bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(o.data);bm.free();return T(o,part)
    wood(.72,[(.099,.0155,.0120,.0085),(.103,.0175,.0140,.0080),(.130,.0205,.0160,.0065),(.170,.0210,.0165,.0060),(.215,.0190,.0145,.0075),(.232,.0170,.0125,.0085),(.235,.0155,.0110,.0090)]);wood(.75,[(.120,.0130,.0085,.0430),(.124,.0150,.0105,.0435),(.170,.0155,.0110,.0440),(.222,.0145,.0100,.0435),(.226,.0125,.0080,.0430)]);[bx("Vent",(.0300,.0120,.0120),DK,(0,y,.0245),b=.0020) for y in(.140,.166,.192)]
    wood(.80,[(-.123,.0140,.0175,.0030),(-.128,.0155,.0195,.0025),(-.165,.0165,.0230,-.0020),(-.220,.0185,.0330,-.0110),(-.285,.0195,.0480,-.0220),(-.322,.0195,.0545,-.0270),(-.326,.0180,.0530,-.0270)]);plate("Butt",[(-.326,.026),(-.332,.022),(-.334,-.078),(-.327,-.082)],.0370,PL,b=.0016)
    plate("RearBlock",[(.078,.020),(.118,.020),(.118,.052),(.100,.058),(.078,.056)],.0230,BL,b=.0014);plate("Leaf",[(.113,.0570),(.072,.0560),(.069,.0630),(.075,.0650),(.113,.0605)],.0130,BL,b=.0006);bx("LeafNotch",(.0022,.0062,.0035),DK,(0,.0715,.0642),b=0);bx("LeafSlide",(.0170,.0070,.0085),BL,(0,.093,.0600),b=.0014)
    bore("Barrel",[(.0045,.4045),(.0070,.405),(.0076,.403),(.0076,.262),(.0088,.258),(.0088,.100),(0,.099)],z,BL);bore("Brake",[(.0050,.4265),(.0088,.4270),(.0098,.4250),(.0098,.3960),(.0078,.3945)],z,PL);plate("Slant",[(.4270,.0185),(.4400,.0185),(.4400,.0235),(.4270,.0300)],.0150,PL,b=.0020,seg=3);bore("Bore",[(.0046,.4262),(.0046,.400),(0,.399)],z,DK);tube("Gas",.0078,.118,.300,.0455,BL);plate("GasBlock",[(.262,.0190),(.298,.0190),(.308,.0400),(.302,.0545),(.268,.0545),(.258,.040)],.0190,PL,b=.0016)
    plate("SightBase",[(.345,.0195),(.382,.0195),(.382,.0390),(.372,.0640),(.357,.0640),(.345,.0390)],.0165,PL,b=.0014);[sw("Ear",[(s*.0070,.3645,.060),(s*.0098,.3645,.0700),(s*.0072,.3645,.0800)],rect(.0030,.0100,.3),PL,up=(0,1,0)) for s in(-1,1)];T(cyl("Post",.0011,.0170,BL,(0,.3645,.0680),(0,0,0),10,0),"Body");tube("Rod",.0028,.235,.398,.0135,ST,n=12);[sw("Sling",[(-.0165,y+.010*math.cos(a),q+.010*math.sin(a)) for a in np.linspace(0,TAU,14)[:-1]],disc(.0014,6),ST,closed=True) for y,q in((-.255,-.045),(.268,.012))]
def port12():
    z=.0270
    plate("Receiver",[(.082,-.004),(.082,.036),(.060,.0395),(-.064,.0395),(-.096,.0300),(-.116,.0160),(-.116,-.0060),(-.088,-.0135),(.064,-.0135)],.0340,BL,b=.0045,seg=5);bx("LoadPort",(.0240,.072,.0020),DK,(0,.014,-.0132),b=.0008);plate("Carrier",[(-.018,-.0140),(.048,-.0140),(.048,-.0155),(-.018,-.0155)],.0220,ST,b=.0005);[pin("Pin",.0030,.0346,ST,y,q) for y,q in((-.058,-.004),(-.020,.002))];plate("Engrave",[(.050,.006),(.050,.028),(-.040,.028),(-.060,.018),(-.050,.006)],.0345,BL,b=.0010)
    bore("Barrel",[(.0093,.5400),(.0112,.5405),(.0116,.5385),(.0116,.150),(.0135,.120),(.0140,.080),(0,.079)],z,BL,n=40);bore("Bore",[(.0094,.5397),(.0094,.500),(0,.499)],z,DK);T(lathe("Bead",[(0,.0036),(.0020,.0028),(.0026,.0010),(.0016,-.0010)],BR,14,(0,.528,z+.0125)),"Body");tube("MagTube",.0125,.080,.392,-.0005,BL,n=36);tube("MagCap",.0140,.390,.412,-.0005,BL,n=36,b=.0020);[bx("CapKnurl",(.0012,.014,.0012),PL,(.0140*math.cos(a),.401,-.0005+.0140*math.sin(a)),b=0) for a in np.linspace(0,TAU,25)[:-1]];plate("Hanger",[(.380,-.006),(.392,-.006),(.392,.024),(.380,.024)],.0120,BL,b=.0016)
    # corn-cob fore-end that really slides
    pr=[(.0130,.150),(.0190,.152)]
    for i in range(13): y=.158+i*.0110;pr+=[(.0205,y),(.0222,y+.0030),(.0222,y+.0062),(.0200,y+.0092)]
    pr+=[(.0190,.304),(.0130,.306)];bore("ForeEnd",pr,-.0005,WD,"Action",36);[bx("ActionBar",(.0040,.110,.0080),ST,(s*.0142,.110,.000),"Action",b=.0008) for s in(-1,1)]
    sw("Guard",[(0,y,q) for y,q in [(-.066,-.0115),(-.0665,-.026)]+arc(-.044,-.0275,.0225,180,352,13)+[(-.018,-.024),(-.006,-.0130)]],rect(.0120,.0042,.5),BL);T(sweep("Trig",[(0,-.040,-.010),(0,-.037,-.021),(0,-.039,-.031),(0,-.045,-.037)],rect(.0072,.0046,.45),BL,False,(1,0,0)),"Trigger");T(cyl("Safety",.0040,.0160,BL,(0,-.0600,-.0165),(0,math.pi/2,0),14,.0006),"Body")
    rows=[]       # stock: wrist with a soft pistol curve, comb, butt
    for y,w,h,cz in((-.112,.0155,.0155,.0110),(-.118,.0165,.0185,.0090),(-.150,.0165,.0195,-.0010),(-.185,.0165,.0215,-.0140),(-.225,.0185,.0310,-.0235),(-.275,.0200,.0440,-.0320),(-.322,.0210,.0560,-.0405),(-.345,.0205,.0610,-.0440)): rows.append([(w*math.copysign(abs(math.cos(a))**.85,math.cos(a)),y,cz+h*math.copysign(abs(math.sin(a))**.85,math.sin(a))) for a in np.linspace(0,TAU,33)[:-1]])
    o=grid_obj("Stock",np.array(rows),WD,True);bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(o.data);bm.free();T(o,"Body");plate("Pad",[(-.345,.0170),(-.358,.0160),(-.361,-.045),(-.358,-.1050),(-.345,-.1040)],.0400,GR,b=.0060,seg=4);[sw("Chk",[(s*.0163,-.150-.0045*i,.004-.0016*i),(s*.0165,-.172-.0045*i,-.022-.0020*i)],disc(.0008,5),WD,up=(s,0,0)) for s in(-1,1) for i in range(9)]
def rounds():
    def case(p,prof,mat,cap=None): T(lathe(p,prof,mat,20,(0,0,0),(-math.pi/2,0,0)),p)
    case("Case9",[(0,-.0095),(.0049,-.0095),(.0049,-.0085),(.0043,-.0080),(.0043,-.0073),(.0049,-.0068),(.0048,.0095),(.0044,.0095),(.0044,-.0060),(0,-.0060)],BR);case("Case762",[(0,-.0195),(.0057,-.0195),(.0057,-.0182),(.0049,-.0178),(.0049,-.0168),(.0056,-.0163),(.0050,.0110),(.0043,.0135),(.0042,.0195),(.0039,.0195),(.0039,-.0150),(0,-.0150)],BR)
    case("Shell12",[(0,-.0300),(.0110,-.0300),(.0110,-.0285),(.0103,-.0282),(.0103,-.0170)],BR);case("Shell12",[(.0102,-.0170),(.0101,.0300),(.0094,.0300),(.0094,-.0160),(0,-.0160)],RD);case("Bullet",[(0,-.0070),(.0044,-.0070),(.0045,-.0010),(.0040,.0040),(.0026,.0074),(0,.0088)],BR)
GUNS=dict(Nile9=(nile9,1024),KiteC=(kitec,1024),Port12=(port12,1024),Rounds=(rounds,512))
def make(n):
    fn,size=GUNS[n];reset();mats();fn();os.makedirs(OUT,exist_ok=True);os.makedirs(PIC,exist_ok=True);bpy.ops.wm.save_as_mainfile(filepath=f"{HERE}/{n}.blend",compress=True);obs=[o for o in bpy.data.objects if o.type=="MESH"]
    for o in obs: apply(o);at=o.data.attributes.new("part","INT","FACE");at.data.foreach_set("value",[int(o.get("part",0))]*len(o.data.polygons))
    o=bake(n,obs,size);bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.shade_smooth_by_angle(angle=math.radians(34));m=o.modifiers.new("WN","WEIGHTED_NORMAL");m.keep_sharp=True;apply(o);res=[];a=np.empty(len(o.data.polygons),int);o.data.attributes["part"].data.foreach_get("value",a)
    o.name="Source"
    for i,p in enumerate(PARTS_):
        if (a==i).any(): c=dup(o,p);bm=bmesh.new();bm.from_mesh(c.data);ly=bm.faces.layers.int["part"];bmesh.ops.delete(bm,geom=[f for f in bm.faces if f[ly]!=i],context="FACES");bm.to_mesh(c.data);bm.free();res.append(c)
    if n!="Rounds":     # one light mesh for a weapon in someone else's hand
        h=dup(o,"Held");m=h.modifiers.new("D","DECIMATE");m.ratio=1600/sum(len(p.vertices)-2 for p in h.data.polygons);m=h.modifiers.new("N","DATA_TRANSFER");m.object=o;m.use_loop_data=True;m.data_types_loops={"CUSTOM_NORMAL"};m.loop_mapping="POLYINTERP_NEAREST";apply(h);res.append(h)
    kill(o);bpy.ops.object.select_all(action="DESELECT");[c.select_set(True) for c in res];bpy.ops.export_scene.fbx(filepath=f"{OUT}/{n}.fbx",use_selection=True,object_types={"MESH"},apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",bake_space_transform=True,mesh_smooth_type="FACE",add_leaf_bones=False,path_mode="STRIP");print("GUN",n,{c.name:sum(len(p.vertices)-2 for p in c.data.polygons) for c in res},flush=True)
    if n!="Rounds": kill(res.pop())
    if n=="Rounds": [setattr(c,"location",(i*.03-.045,0,0)) for i,c in enumerate(res)]
    bpy.ops.object.select_all(action="DESELECT");[c.select_set(True) for c in res];bpy.context.view_layer.objects.active=res[0];bpy.ops.object.transform_apply(location=True);bpy.ops.object.join();o=bpy.context.view_layer.objects.active
    for k,v in enumerate(((1,.16,.12),(-.62,-.7,.45))): picture(o,f"{PIC}/gun_{n}_{k}.png",(1100,620),view=v,dist=3.1,tex=(f"{OUT}/{n}_Base.png",f"{OUT}/{n}_Surface.png"))
if __name__=="__main__":
    for n in (sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []) or GUNS: make(n)
