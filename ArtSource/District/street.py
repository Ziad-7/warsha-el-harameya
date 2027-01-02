"""Street and building parts.   blender -b -P street.py -- [Building Street]
Each kit is many small meshes on one baked texture, so a whole block draws with one material. X across, Y out of the wall, Z up, metres.
Meshes that replace a plain box are centred on it and carry their nominal size in KITS, which DistrictStreetSkin.cs repeats."""
import sys,os,math,random;HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE,os.path.join(HERE,"..","Vehicles"),os.path.join(HERE,"..","Cast","blender")]
import cars;from cars import *
OUT=os.path.normpath(HERE+"/../../Assets/DistrictUnit/Meshes/Street");cars.OUT=OUT;PIC=os.environ.get("CAST_PICTURES",HERE+"/pictures");cur=[""];NAMES=[]
def T(o): o["nm"]=cur[0];return o
def part(n): cur[0]=n;NAMES.append(n)
def bx(size,mat,loc=(0,0,0),rot=(0,0,0),b=.004,seg=1):
    if LOW: b=0
    return T(box("b",size,mat,loc,rot,b,seg))
def cy(r,h,mat,loc=(0,0,0),rot=(0,0,0),n=16,b=0,r2=None): return T(cyl("c",r,h,mat,loc,rot,n,b,r2))
def sw(path,prof,mat,closed=False,up=(0,0,1)): return T(sweep("s",path,prof,mat,closed,up))
def la(prof,mat,n=24,loc=(0,0,0),rot=(0,0,0)): return T(lathe("l",prof,mat,n,loc,rot))
def sheet(P,mat): return T(grid_obj("g",np.array(P),mat))
LOW=False
def louvre(w,h,loc,ang,mat,hinge,n=12):
    """Wooden shutter leaf: frame, mid rail, slats. Hinged on its left (-1) or right (+1) edge."""
    R=Matrix.Translation(loc)@Matrix.Rotation(ang,4,"Z");f=.055;off=-hinge*w/2;L=[]
    if LOW: o=box("lf",(w,.030,h),mat,(off,0,0),(0,0,0),0);o.matrix_world=R@o.matrix_world;T(o);return
    for s in(-1,1): L.append(box("st",(f,.034,h),mat,(off+s*(w-f)/2,0,0),(0,0,0),.003,1))
    for z in(-h/2+f/2,0,h/2-f/2): L.append(box("rl",(w-2*f,.032,f*(1.3 if z else 1)),mat,(off,0,z),(0,0,0),.003,1))
    for i in range(n):
        z=-h/2+f+(h-2*f)*(i+.5)/n
        if abs(z)>f*.6: L.append(box("sl",(w-2*f+.004,.030,.006),mat,(off,0,z),(.75,0,0),0))
    for o in L: o.matrix_world=R@o.matrix_world;T(o)
def window(w,h,M,kind):
    """Opening from z=0 to h, wall face at y=0, glass 0.15 behind it."""
    fr=M["wood"] if kind!="C" else M["alu"];y=-.15;bx((w+.24,.20,.06),M["conc"],(0,.045,-.03),b=.008)
    for s in(-1,1): bx((.055,.07,h),fr,(s*(w/2-.0275),y+.01,h/2))
    for z in(.0275,h-.0275): bx((w,.07,.055),fr,(0,y+.01,z))
    bx((w-.06,.006,h-.06),M["glass"],(0,y-.005,h/2),b=0)
    if kind=="C": bx((.05,.05,h-.1),fr,(0,y+.02,h/2));bx((w-.1,.03,.035),fr,(0,y+.02,h*.72))
    else:
        bx((.07,.055,h-.1),fr,(0,y+.015,h/2))
        for s in(-1,1): bx((w/2-.09,.035,.03),fr,(s*w/4,y+.012,h*.64))
        sh=M["teal"] if kind=="A" else M["green"] if kind=="B" else M["wood"]
        for s in(-1,1): louvre(w/2+.01,h+.02,(s*(w/2+.005),.030 if kind=="A" else -.030,h/2),(s*-1*math.radians(168) if s>0 else math.radians(168)) if kind=="A" else 0,sh,s)
def balcony_door(M):
    w,h=1.30,2.25;bx((.06,.08,h),M["wood"],(-w/2+.03,-.14,h/2));bx((.06,.08,h),M["wood"],(w/2-.03,-.14,h/2));bx((w,.08,.07),M["wood"],(0,-.14,h-.035));bx((w-.1,.006,h*.62),M["glass"],(0,-.155,h*.64),b=0);[bx((w/2-.09,.035,h*.30),M["wood"],(s*w/4,-.15,h*.17)) for s in(-1,1)];bx((.10,.05,h-.08),M["wood"],(0,-.135,h/2));louvre(w/2,h-.02,(-w/2,.03,h/2),math.radians(160),M["teal"],-1,28);louvre(w/2,h-.02,(w/2,.03,h/2),math.radians(-172),M["teal"],1,28)
def garment(kind,M,m):
    """Cloth hanging from a line: pinned at two points, folded by its weight."""
    r=random.Random(kind);W,H=.55,.72;nx,nz=17,13;P=[]
    for j in range(nz+1):
        v=j/nz;row=[]
        for i in range(nx+1):
            u=i/nx;half=.5
            if kind=="shirt": half=.5 if v<.24 else .36
            if kind=="trousers": half=.30+.06*v
            x=(u-.5)*2*half*W;sag=.022*math.cos(u*math.pi*2)*(1-v);y=(.016*math.sin(u*9+r.random()*.15)+.010*math.sin(u*17+2))*(.35+v);row.append((x,y,H/2-v*H-abs(sag)*(1 if 0<u<1 else 0)))
        P.append(row)
    o=sheet(P,m)
    if kind=="trousers": bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.delete(bm,geom=[f for f in bm.faces if abs(f.calc_center_median().x)<.022 and f.calc_center_median().z<.14],context="FACES");bm.to_mesh(o.data);bm.free()
    solid(o,.006,0);[bx((.012,.016,.055),M["wood"],(s*(.17 if kind=="trousers" else .24),0,H/2+.01),b=0) for s in(-1,1)]
def building(M):
    part("WinA");window(1.10,1.35,M,"A");part("WinB");window(1.10,1.35,M,"B");part("WinC");window(1.40,1.20,M,"C")
    part("WinGrille");window(1.10,1.20,M,"C");[bx((.014,.014,1.20),M["iron"],(-.5+i*.125,.02,.60),b=0) for i in range(9)];[bx((1.10,.016,.022),M["iron"],(0,.02,z),b=0) for z in(.03,.40,.80,1.17)];[sw([(x+.055*math.cos(a),.02,.60+.14*math.sin(a)) for a in np.linspace(0,TAU,13)[:-1]],disc(.006,4),M["iron"],True,(0,1,0)) for x in(-.3125,.0625,.3125)]
    part("BalconyDoor");balcony_door(M)
    part("BalconySlab");bx((3.8,1.4,.14),M["conc"],(0,0,.02),b=.01);bx((3.86,.07,.06),M["conc"],(0,.70,.06),b=.012,seg=2);[bx((.10,.9,.16),M["conc"],(x,-.25,-.10),(-.16,0,0),b=.01) for x in(-1.5,0,1.5)]
    part("BalconyRail");W,H=3.8,.95;bx((W,.05,.035),M["iron"],(0,0,H/2-.018),b=.006);bx((W,.022,.016),M["iron"],(0,0,-H/2+.06),b=0);bx((W,.022,.016),M["iron"],(0,0,H/2-.17),b=0);n=34
    for i in range(n+1): bx((.013,.013,H-.02),M["iron"],(-W/2+.01+(W-.02)*i/n,0,-.01),b=0)
    for i in range(0,n,2): x=-W/2+.01+(W-.02)*(i+1)/n;sw([(x+.046*math.cos(a),0,-.02+.10*math.sin(a)) for a in np.linspace(0,TAU,11)[:-1]],disc(.005,4),M["iron"],True,(0,1,0))
    part("Entrance");w,h=1.60,2.60;[bx((.08,.10,h),M["iron"],(s*(w/2-.04),-.12,h/2)) for s in(-1,1)];bx((w,.10,.08),M["iron"],(0,-.12,h-.04));bx((w,.06,.06),M["iron"],(0,-.12,2.12));bx((w-.1,.008,h-.1),M["glass"],(0,-.16,h/2),b=0)
    for s in(-1,1):
        bx((w/2-.09,.03,.62),M["green"],(s*w/4,-.12,.38));[bx((.020,.020,1.40),M["iron"],(s*(.10+.11*i),-.12,1.40),b=0) for i in range(6)];[sw([(s*(.375+k*.17)+.07*math.cos(a),-.11,1.38+.20*math.sin(a)) for a in np.linspace(0,TAU,13)[:-1]],disc(.008,4),M["iron"],True,(0,1,0)) for k in(-1,1)];bx((.02,.05,.16),M["steel"],(s*.06,-.08,1.05))
    bx((w+.5,.45,.15),M["conc"],(0,.22,.075),b=.012,seg=2);bx((w+.5,.60,.12),M["conc"],(0,.24,h+.14),b=.012,seg=2)
    part("ShopFrame");W,H=3.6,3.0;[bx((.11,.13,H),M["steel"],(s*(W/2+.02),0,0),b=.006) for s in(-1,1)];bx((W+.34,.36,.36),M["steel"],(0,.06,H/2+.14),b=.02,seg=2);bx((W,.06,.07),M["steel"],(0,.05,-H/2+.05),b=.006);[bx((.07,.05,.11),M["iron"],(s*.95,.11,-H/2+.12),b=.008) for s in(-1,1)];bx((.30,.05,.05),M["iron"],(0,.11,-H/2+.55),b=.012)
    part("AC");bx((.82,.34,.56),M["white"],(0,0,.0),b=.018,seg=2);cy(.215,.02,M["dark"],(-.12,.168,0),(math.pi/2,0,0),28);[sw([(-.12+r*math.cos(a),.186,r*math.sin(a)) for a in np.linspace(0,TAU,25)[:-1]],disc(.0035,4),M["steel"],True,(0,1,0)) for r in(.05,.10,.15,.205)];[bx((.43,.006,.006),M["steel"],(-.12,.186,0),(0,a,0),b=0) for a in(0,1.05,2.09)];[bx((.20,.010,.008),M["dark"],(.27,.172,.16-.032*i),b=0) for i in range(6)];[bx((.035,.46,.035),M["iron"],(s*.30,-.04,-.30),b=0) for s in(-1,1)];[bx((.035,.035,.34),M["iron"],(s*.30,-.20,-.16),(-.0,0,0),b=0) for s in(-1,1)];sw([(.38,-.10,-.10),(.45,-.12,-.16),(.46,-.19,-.34),(.46,-.20,-.62)],disc(.016,6),M["white"])
    for k,m in(("shirt","clothA"),("trousers","clothB"),("towel","clothC")): part("Laundry_"+k);garment(k,M,M[m])
    part("Pipe");cy(.055,3.4,M["steel"],(0,0,0),n=12);[cy(.072,.09,M["steel"],(0,0,z),n=12) for z in(-1.62,0)];[bx((.20,.05,.025),M["iron"],(0,-.05,z),b=0) for z in(-1.0,1.0)]
    part("Meter");bx((.34,.16,.46),M["steel"],(0,.08,0),b=.012,seg=2);bx((.18,.01,.14),M["glass"],(0,.163,.08),b=0);sw([(-.10,.06,.22),(-.10,.05,.8),(-.13,.03,1.5)],disc(.014,6),M["dark"]);sw([(.06,.06,.22),(.07,.05,.7),(.02,.03,1.4)],disc(.012,6),M["dark"])
    part("WaterTank");la([(0,.50),(.10,.50),(.11,.47),(.20,.465),(.42,.40),(.485,.33),(.49,.20),(.475,.18),(.475,.02),(.49,0),(.49,-.14),(.475,-.16),(.475,-.28),(.49,-.30),(.48,-.38),(0,-.38)],M["white"],28);[bx((.05,.05,.13),M["iron"],(s*.32,t*.32,-.435),b=0) for s in(-1,1) for t in(-1,1)];bx((.86,.86,.03),M["iron"],(0,0,-.385),b=0);sw([(.47,0,-.30),(.56,0,-.33),(.57,0,-.5)],disc(.018,6),M["steel"])
    part("Dish");R=.5;la([(0,.0),(.10,.006),(.20,.026),(.30,.060),(.40,.108),(R,.170),(R+.006,.176),(R+.004,.164),(.40,.098),(.30,.050),(.20,.016),(.10,-.004),(0,-.010)],M["white"],32);sw([(0,-.46,.13),(0,-.30,.30),(0,-.02,.46)],disc(.012,6),M["steel"],up=(1,0,0));cy(.030,.09,M["dark"],(0,0,.44),(.1,0,0),12);bx((.08,.16,.10),M["iron"],(0,0,-.06),b=0)
def building_low(M):
    """The same openings for the back walls and for anything past about forty metres: one box per leaf, no slats."""
    global LOW;LOW=True
    for k,a in(("A",(1.10,1.35)),("B",(1.10,1.35)),("C",(1.40,1.20))): part("Win"+k+"_Low");window(*a,M,k)
    part("BalconyDoor_Low");balcony_door(M);W,H=3.8,.95;part("BalconyRail_Low");bx((W,.05,.035),M["iron"],(0,0,H/2-.018));bx((W,.022,.02),M["iron"],(0,0,-H/2+.06));[bx((.022,.016,H-.04),M["iron"],(-W/2+.02+(W-.04)*i/17,0,-.01)) for i in range(18)];LOW=False
def heap(M,mat,shape,seed):
    r=random.Random(seed);W,D,H=1.0,1.3,.30;k=0;bm=bmesh.new();step=.135 if shape!="leaf" else .17;y=-D/2+step/2
    while y<D/2:
        x=-W/2+step/2+(step/2 if k%2 else 0)
        while x<W/2:
            e=1-max(abs(x)/(W/2),abs(y)/(D/2))**2.6;z=-H/2+H*.72*max(0,e)**.6+r.uniform(-.012,.012);v=bmesh.ops.create_icosphere(bm,subdivisions=1,radius=step*.56)["verts"];s=(1,1,.92) if shape=="round" else (1.75,.72,.72) if shape=="long" else (1.25,1.15,.75);bmesh.ops.scale(bm,vec=s,verts=v);bmesh.ops.rotate(bm,cent=(0,0,0),matrix=Matrix.Rotation(r.uniform(-.5,.5),3,"Z")@Matrix.Rotation(r.uniform(-.25,.25),3,"X"),verts=v)
            if shape=="leaf": [setattr(q,"co",q.co*r.uniform(.72,1.28)) for q in v]
            bmesh.ops.translate(bm,vec=(x+r.uniform(-.01,.01),y+r.uniform(-.01,.01),z),verts=v);x+=step
        y+=step*.88;k+=1
    bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.normal.z<-.55],context="FACES");T(obj("heap",bm,mat));bx((W*.98,D*.98,H*.5),mat,(0,0,-H*.25),b=0)
def palm(M,leaves,parts_,rings):
    r=random.Random(5)
    prof=[(0,-4.2)];n=rings
    for i in range(n): z=-4.2+8.3*i/n;q=.30-.12*min(1,i/8)-.03*i/n;prof+=[(q,z),(q*.90,z+8.3/n*.55)]
    prof+=[(.20,4.1),(.16,4.35),(0,4.5)];la(prof,M["trunk"],12)
    for k in range(leaves):
        a=k*2.399;tier=k/leaves;L=3.1-.5*tier;el=math.radians(72-95*(1-tier));pts=[]
        for i in range(9):
            t=i/8;rr=.10+L*t*math.cos(el)*(1-.10*t)+L*.18*t*t*(1 if el>0 else .2);zz=4.25+L*t*math.sin(el)-L*.42*t**2.1*(1 if el>-.3 else .5);pts.append(Vector((rr*math.cos(a),rr*math.sin(a),zz)))
        sw(pts,rect(.05,.028,.3),M["frond2"],up=(0,0,1));V=[];bm=bmesh.new();side=Vector((-math.sin(a),math.cos(a),0))
        for i in range(1,parts_):
            t=i/parts_;j=min(7,int(t*8));p=pts[j].lerp(pts[j+1],t*8-j);d=(pts[j+1]-pts[j]).normalized();ln=.62*math.sin(math.pi*min(1,.18+.80*t))**.7
            for s in(-1,1):
                tip=p+(side*s*.80+d*.62+Vector((0,0,-.22-.15*r.random()))).normalized()*ln;w=d*(.030*26/parts_);bm.faces.new([bm.verts.new(p-w),bm.verts.new(p+w),bm.verts.new(p.lerp(tip,.55)+w*.9+Vector((0,0,.02))),bm.verts.new(tip),bm.verts.new(p.lerp(tip,.55)-w*.9+Vector((0,0,.02)))])
        T(obj("leaf",bm,M["frond"]))
    [la([(0,-.05),(.05,-.03),(.055,.03),(0,.06)],M["rust"],6,(.34*math.cos(a)*(.7+.3*r.random()),.34*math.sin(a),3.75+.25*r.random())) for a in np.linspace(0,TAU,15)[:-1]]
def street(M):
    part("LampPole");la([(0,-3.6),(.19,-3.6),(.19,-3.56),(.125,-3.50),(.120,-2.55),(.105,-2.48),(.078,-2.44),(.045,3.45),(.045,3.6),(0,3.6)],M["lamp"],14);bx((.11,.012,.34),M["iron"],(0,.118,-2.95),b=.003);cy(.088,.05,M["steel"],(0,0,-.2),n=14)
    part("LampArm");sw([(0,-1.05,-.10),(0,-.96,.02),(0,-.70,.12),(0,-.2,.18),(0,.55,.16),(0,1.0,.05)],disc(.030,8),M["lamp"],up=(1,0,0));sw([(0,-1.05,-.55),(0,-.75,-.22),(0,-.45,.14)],disc(.014,6),M["lamp"],up=(1,0,0))
    part("LampHead");o=bx((.34,.74,.16),M["steel"],(0,0,.04),b=.055,seg=3);bx((.27,.50,.05),M["amber"],(0,.07,-.045),b=.02,seg=2);cy(.045,.18,M["steel"],(0,-.38,.04),(math.pi/2,0,0),10)
    part("Bollard");la([(0,-.42),(.12,-.42),(.12,-.38),(.105,-.36),(.088,.30),(.10,.32),(.10,.36),(.070,.41),(0,.42)],M["conc"],16);cy(.1005,.09,M["yellow"],(0,0,.14),n=16,r2=.0985)
    part("Bin");la([(0,-.46),(.24,-.46),(.25,-.44),(.275,.30),(.285,.31),(.285,.34),(.27,.34),(.20,.44),(.06,.46),(0,.46)],M["green"],20);[la([(.262,z-.012),(.280,z),(.262+.008,z+.012)],M["green"],20) for z in(-.20,.05)];bx((.20,.10,.02),M["iron"],(0,0,.47),b=.004)
    part("Crate");W,D,H=1.12,1.42,.30;[bx((W,.022,.075),M["pale"],(0,s*(D/2-.011),z)) for s in(-1,1) for z in(-.105,0,.105)];[bx((.022,D-.05,.075),M["pale"],(s*(W/2-.011),0,z)) for s in(-1,1) for z in(-.105,0,.105)];[bx((.05,.05,H),M["pale"],(s*(W/2-.045),t*(D/2-.045),0)) for s in(-1,1) for t in(-1,1)];[bx((W-.05,.16,.016),M["pale"],(0,-D/2+.11+i*.20,-H/2+.01)) for i in range(7)]
    part("CrateBig");W,D,H=1.5,1.2,.9;bx((W-.08,D-.08,H-.06),M["dark"],b=0)
    for z in np.linspace(-.36,.36,6): [bx((W,.024,.125),M["pale"],(0,s*(D/2-.012),z)) for s in(-1,1)];[bx((.024,D-.06,.125),M["pale"],(s*(W/2-.012),0,z)) for s in(-1,1)]
    [bx((W-.03,.155,.022),M["pale"],(0,-D/2+.10+i*.20,H/2-.011)) for i in range(6)];[bx((.085,.030,H),M["pale"],(s*(W/2-.10),t*(D/2+.010),0)) for s in(-1,1) for t in(-1,1)]
    part("Pallet");[bx((1.4,.105,.020),M["grey"],(0,-.54+.18*i,.070)) for i in range(7)];[bx((.10,1.2,.10),M["grey"],(x,0,.010)) for x in(-.64,0,.64)];[bx((1.4,.10,.020),M["grey"],(0,y,-.070)) for y in(-.54,0,.54)]
    part("Table");W,D,H=2.0,1.0,.9;[bx((W,.155,.035),M["pale"],(0,-D/2+.085+i*.166,H/2-.018)) for i in range(6)];[bx((.07,.07,H-.03),M["grey"],(s*(W/2-.09),t*(D/2-.09),-.02)) for s in(-1,1) for t in(-1,1)];[bx((W-.16,.030,.10),M["grey"],(0,t*(D/2-.09),H/2-.09)) for t in(-1,1)];[bx((.030,D-.16,.10),M["grey"],(s*(W/2-.09),0,H/2-.09)) for s in(-1,1)];[bx((W-.20,.18,.022),M["grey"],(0,-.27+.27*i,-H/2+.20)) for i in range(3)]
    part("Counter");W,D,H=3.2,.78,1.0;bx((W-.06,D-.08,H-.05),M["brown"],(0,0,-.025));bx((W,D,.045),M["pale"],(0,0,H/2-.022),b=.008,seg=2);[bx((W/4-.10,.022,H*.62),M["brown"],(-W/2+W/8+i*W/4,t*(D/2-.035),.0),b=.008) for i in range(4) for t in(-1,1)];bx((W-.04,D-.05,.09),M["dark"],(0,0,-H/2+.045),b=0)
    part("Bench");W,D,H=2.2,.58,.56;[bx((W,.125,.035),M["brown"],(0,-.225+i*.15,H/2-.018)) for i in range(4)];[bx((.06,D-.06,H-.04),M["iron"],(s*(W/2-.25),0,-.02),b=.01) for s in(-1,1)]
    part("Sack");P=[]
    for j in range(13):
        v=j/12;z=-.34+.68*v;k=(.86+.14*math.sin(math.pi*v)) if .08<v<.86 else (.80+.06*v/.08 if v<=.08 else .88-.30*((v-.86)/.14)**1.5);P.append([(.37*k*math.copysign(abs(math.cos(a))**.72,math.cos(a))*(1+.02*math.sin(5*a+3*v)),.27*k*math.copysign(abs(math.sin(a))**.72,math.sin(a))*(1+.03*math.sin(4*a+6*v)),z) for a in np.linspace(0,TAU,25)[:-1]])
    o=T(grid_obj("sack",np.array(P),M["jute"],True));bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.holes_fill(bm,edges=[e for e in bm.edges if e.is_boundary],sides=0);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(o.data);bm.free();sw([(x,.0,.335+.03*abs(x)*3) for x in np.linspace(-.25,.25,9)],rect(.05,.055,.4),M["jute"])
    part("Barrel");la([(0,.50),(.455,.50),(.470,.53),(.490,.53),(.495,.50),(.485,.47),(.485,.20),(.50,.175),(.485,.15),(.485,-.15),(.50,-.175),(.485,-.20),(.485,-.50),(.495,-.53),(0,-.53)],M["blue"],28);cy(.05,.02,M["steel"],(.28,0,.51),n=12);cy(.03,.02,M["steel"],(-.28,0,.51),n=10)
    part("BarrelRust");la([(0,.50),(.455,.50),(.470,.53),(.490,.53),(.495,.50),(.485,.47),(.485,.20),(.50,.175),(.485,.15),(.485,-.15),(.50,-.175),(.485,-.20),(.485,-.50),(.495,-.53),(0,-.53)],M["rust"],28);cy(.05,.02,M["steel"],(.28,0,.51),n=12)
    for n_,m,s in(("HeapOrange","orange","round"),("HeapTomato","tomato","round"),("HeapEggplant","egg","long"),("HeapGreens","leaf","leaf")): part(n_);heap(M,M[m],s,n_)
    part("Awning");W,D=4.0,1.7;nx,ny=32,8;ht=lambda u,v:.10-.20*v+.02*math.cos(u*math.pi*8)*math.sin(math.pi*v)-.045*math.sin(math.pi*v);strip=lambda i:M["red"] if (i//2)%2==0 else M["cream"]
    for i in range(0,nx,2):
        P=[[((u/nx-.5)*W,(j/ny-.5)*D,.045*math.cos((u/nx)*math.pi*16)*.35-.05*math.sin(math.pi*j/ny)) for u in(i,i+1,i+2)] for j in range(ny+1)];P+=[[((u/nx-.5)*W,D/2+.012,-.03-q*(.24 if u==i+1 else .17)) for u in(i,i+1,i+2)] for q in(.4,1)];solid(sheet(P,strip(i)),.005,0)
    [sw([(s*(W/2-.05),-D/2,-.45),(s*(W/2-.05),0,-.20),(s*(W/2-.05),D/2-.03,-.04)],disc(.014,6),M["iron"],up=(1,0,0)) for s in(-1,1)];sw([(-W/2,D/2-.02,-.03),(W/2,D/2-.02,-.03)],disc(.016,6),M["iron"])
    part("Canopy");P=[[((i/24-.5),(j/10-.5),.5-.55*math.sin(math.pi*i/24)*math.sin(math.pi*j/10)*.8-.05*abs(math.sin(i*math.pi/4))) for i in range(25)] for j in range(11)];solid(sheet(P,M["tarp"]),.004,0)
    part("Palm");palm(M,26,26,46);part("Palm_Low");palm(M,18,8,8)
    part("Chair");bx((.44,.42,.025),M["white"],(0,0,0),b=.01,seg=2);[bx((.035,.035,.44),M["white"],(s*.19,t*.18,-.22),(t*-.08,s*.08,0),b=.006) for s in(-1,1) for t in(-1,1)];[bx((.045,.014,.40),M["white"],(x,-.215,.22),(.16,0,0),b=.005) for x in(-.15,-.075,0,.075,.15)];bx((.44,.025,.07),M["white"],(0,-.25,.43),(.16,0,0),b=.012,seg=2);[sw([(s*.21,-.20,.22),(s*.235,0,.23),(s*.21,.17,.20),(s*.20,.19,0)],rect(.045,.02,.3),M["white"],up=(0,0,1)) for s in(-1,1)]
    part("Gas");la([(0,-.32),(.13,-.32),(.14,-.28),(.155,-.25),(.155,.05),(.145,.12),(.10,.18),(.05,.20),(.05,.24),(0,.25)],M["gas"],20);sw([(.10*math.cos(a),.10*math.sin(a),.25) for a in np.linspace(.5,TAU-.5,16)],rect(.012,.11,.2),M["gas"])
def mats(kind):
    m=lambda n,a,b,r,me=0,w=.6,g=60,gr=.8:material(n,a,b,r,me,w,g,gr)
    if kind=="Building": return dict(wood=m("Wood","#4f3522","#8d6c4a",.72,0,.25),teal=m("Teal","#3f6a66","#8f8f78",.68,0,.16),green=m("Green","#3d5a40","#8a8a6a",.68,0,.16),alu=m("Alu","#a3a6a6","#c9cccc",.45,.5),glass=m("Glass","#11171b","#1a2228",.08,0,0,20,.25),conc=m("Conc","#8f8a7e","#b3ad9f",.92),iron=m("Iron","#1f2224","#6b3f28",.62,.35,.18),steel=m("Steel","#6f7473","#8a5a3c",.6,.35,.20),dark=m("Dark","#0e0f10","#1a1b1c",.85,0,0),white=m("White","#c6c3b6","#8a7a5e",.58,0,.6),clothA=m("ClothA","#8fa9bd","#c3d2dc",.95,0,.2),clothB=m("ClothB","#2f3e57","#54678a",.95,0,.3),clothC=m("ClothC","#b3563f","#d8a184",.95,0,.2))
    return dict(lamp=m("Lamp","#46504e","#7a4a30",.60,.3,.22),iron=m("Iron","#1f2224","#6b3f28",.62,.35,.18),steel=m("Steel","#7c8180","#8a5a3c",.55,.4,.18),amber=m("Amber","#e6b46a","#f0cf9a",.25,0,0),conc=m("Conc","#8f8a7e","#b3ad9f",.92),yellow=m("Yellow","#b48a24","#8f8a7e",.8,0,.9),green=m("Green","#37503f","#70543a",.6,.2,.8),pale=m("Pale","#9a7a50","#c5a676",.85,0,.5,90),grey=m("Grey","#7a7060","#a39a88",.9,0,.5,90),brown=m("Brown","#5b3a22","#8a6440",.65,0,.6,90),dark=m("Dark","#15120f","#221c17",.95,0,0),jute=m("Jute","#b7a27c","#d2c19c",.97,0,.3,500),blue=m("Blue","#2f5876","#7a4a30",.5,.3,.8),rust=m("Rust","#7a4428","#3b2418",.85,.2,.8),orange=m("Orange","#c8691a","#dc8b2c",.5,0,.5,300),tomato=m("Tomato","#a82a1c","#c9452c",.32,0,.5,300),egg=m("Egg","#2a1830","#4d3050",.25,0,.5,300),leaf=m("Leaf","#3c6128","#7f9c4a",.7,0,.9,300),red=m("Red","#8b2c2a","#b06a58",.9,0,.3),cream=m("Cream","#c9bda0","#dcd2ba",.9,0,.3),tarp=m("Tarp","#4f6c7c","#8ba0a8",.7,0,.4),trunk=m("Trunk","#5d4a36","#8a745a",.95,0,.8,40),frond=m("Frond","#46602f","#7d8a4a",.75,0,.4,30),frond2=m("Frond2","#6d7440","#93935c",.8,0,.4,30),white=m("White","#c9c6bb","#aaa695",.45,0,.4),gas=m("Gas","#3e6c8c","#7a4a30",.5,.3,.8))
def make(kind):
    reset();NAMES.clear();M=mats(kind);building(M) if kind=="Building" else street(M);kind=="Building" and building_low(M);os.makedirs(OUT,exist_ok=True);os.makedirs(PIC,exist_ok=True);obs=[o for o in bpy.data.objects if o.type=="MESH"]
    for o in obs: apply(o);at=o.data.attributes.new("nm","INT","FACE");at.data.foreach_set("value",[NAMES.index(o["nm"])]*len(o.data.polygons));i=NAMES.index(o["nm"]);o.matrix_world=Matrix.Translation(((i%7)*12,(i//7)*12,0))@o.matrix_world      # apart, so nothing shades its neighbour in the bake
    o=bake(kind,obs,2048);o.name="Source";o.data.name="Source";bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50));a=np.empty(len(o.data.polygons),int);o.data.attributes["nm"].data.foreach_get("value",a);res=[]
    for i,p in enumerate(NAMES): c=dup(o,p);bm=bmesh.new();bm.from_mesh(c.data);ly=bm.faces.layers.int["nm"];bmesh.ops.delete(bm,geom=[f for f in bm.faces if f[ly]!=i],context="FACES");bmesh.ops.translate(bm,vec=(-(i%7)*12,-(i//7)*12,0),verts=bm.verts);bm.to_mesh(c.data);bm.free();c.data.name=p;res.append(c)
    bpy.ops.object.select_all(action="DESELECT");[c.select_set(True) for c in res];bpy.ops.export_scene.fbx(filepath=f"{OUT}/{kind}.fbx",use_selection=True,object_types={"MESH"},apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",bake_space_transform=True,mesh_smooth_type="FACE",add_leaf_bones=False,path_mode="STRIP")
    print("KIT",kind,{c.name:(sum(len(p.vertices)-2 for p in c.data.polygons),tuple(round(v,2) for v in c.dimensions)) for c in res},flush=True)
    kill(o);x=0;rows=[0,0]
    for c in res: big=c.name.startswith("Palm");w=c.dimensions.x;k=0 if not big else 1;c.location=(rows[0]+w/2,0,0);rows[0]+=w+.35
    for c in res: c.rotation_euler=(0,0,0)
    bpy.ops.object.select_all(action="DESELECT");[c.select_set(True) for c in res];bpy.context.view_layer.objects.active=res[0];bpy.ops.object.transform_apply(location=True);bpy.ops.object.join();o=bpy.context.view_layer.objects.active
    picture(o,f"{PIC}/kit_{kind}.png",(2000,620),view=(.0,1,.18),dist=1.15,tex=(f"{OUT}/{kind}_Base.png",f"{OUT}/{kind}_Surface.png"))
if __name__=="__main__":
    for n in (sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []) or ("Building","Street"): make(n)
