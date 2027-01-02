"""Vehicles of El Marsa, modelled in Blender 4.5.   blender -b -P cars.py -- [Sedan Taxi Pickup Van Coach]
Author space: X = right in the game, Y = forward, Z = up, metres, wheels on Z=0. Each body is lofted from a side profile, a plan and a section,
then doors and windows are really cut out of it: shut lines, pillars and glass are the same surface.
Out: Assets/DistrictUnit/Vehicles/<name>.fbx (named parts), baked <name>_Base / _Surface, and the editable <name>.blend here."""
import sys,os,math;HERE=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[HERE,os.path.join(HERE,"..","Cast","blender")]
from kit import *
OUT=os.path.normpath(HERE+"/../../Assets/DistrictUnit/Vehicles");PIC=os.environ.get("CAST_PICTURES",HERE+"/pictures")
TAU=2*math.pi;FLIP=False
PARTS=["Body","DoorFL","DoorFR","DoorRL","DoorRR","Wheel","Steering","RearDoor"]
def interp(t,pts): xs=[p[0] for p in pts];return float(np.interp(t,xs,[p[1] for p in pts]))
def tag(o,part): o["part"]=PARTS.index(part);return o
def grid_obj(name,P,mat,closed=False):
    """P: rows x cols x 3."""
    r,c=P.shape[:2];bm=bmesh.new();V=[[bm.verts.new(P[i,j]) for j in range(c)] for i in range(r)]
    for i in range(r-1):
        for j in range(c if closed else c-1): k=(j+1)%c;bm.faces.new((V[i][j],V[i][k],V[i+1][k],V[i+1][j]))
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);return obj(name,bm,mat)
def apply(o):
    bpy.context.view_layer.objects.active=o;bpy.ops.object.select_all(action="DESELECT");o.select_set(True);bpy.ops.object.convert(target="MESH");return o
def prism(name,poly,axis,a,b,r=.0):
    """Polygon with rounded corners, extruded along X ('x': poly is (y,z)) or Y ('y': poly is (x,z))."""
    pts=[]
    n=len(poly)
    for i,(p,q) in enumerate(poly):
        if r<=0: pts.append((p,q));continue
        A=Vector(poly[i-1]);B=Vector((p,q));C=Vector(poly[(i+1)%n]);u=(A-B);v=(C-B);k=min(r,u.length*.45,v.length*.45);s=B+u.normalized()*k;e=B+v.normalized()*k
        for t in(0,.25,.5,.75,1): pts.append(tuple(s.lerp(B,t).lerp(B.lerp(e,t),t)))
    bm=bmesh.new();f=lambda p,d:(d,p[0],p[1]) if axis=="x" else (p[0],d,p[1]);A=[bm.verts.new(f(p,a)) for p in pts];B=[bm.verts.new(f(p,b)) for p in pts];bm.faces.new(A);bm.faces.new(B[::-1])
    for i in range(len(pts)): j=(i+1)%len(pts);bm.faces.new((A[i],B[i],B[j],A[j]))
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);m=bpy.data.meshes.new(name);bm.to_mesh(m);bm.free();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);return o
def shrink(poly,d):
    c=Vector((sum(p[0] for p in poly)/len(poly),sum(p[1] for p in poly)/len(poly)));n=len(poly);o=[]
    area=sum(poly[i][0]*poly[(i+1)%n][1]-poly[(i+1)%n][0]*poly[i][1] for i in range(n));sg=1 if area>0 else -1
    for i in range(n):
        a,b,e=Vector(poly[i-1]),Vector(poly[i]),Vector(poly[(i+1)%n]);u=(b-a).normalized();v=(e-b).normalized();nu=Vector((-u.y,u.x))*sg;nv=Vector((-v.y,v.x))*sg;m=(nu+nv);m=m/max(.3,m.dot(nu));o.append(tuple(b+m*d))
    return o
def boolean(o,cutters,op="DIFFERENCE"):
    for c in cutters: m=o.modifiers.new("B","BOOLEAN");m.object=c;m.operation=op;m.solver="EXACT"
    apply(o);return o
def dup(o,name): c=o.copy();c.data=o.data.copy();c.name=name;bpy.context.collection.objects.link(c);return c
def kill(*os_):
    for o in os_: bpy.data.objects.remove(o)
def smooth_from(o,ref,dist=.004):
    """Keep the reflections of the uncut panel after cutting holes in it."""
    bpy.context.view_layer.objects.active=o;bpy.ops.object.select_all(action="DESELECT");o.select_set(True);bpy.ops.object.shade_smooth_by_angle(angle=math.radians(32));m=o.modifiers.new("N","DATA_TRANSFER");m.object=ref;m.use_loop_data=True;m.data_types_loops={"CUSTOM_NORMAL"};m.loop_mapping="POLYINTERP_NEAREST";m.use_max_distance=True;m.max_distance=dist;apply(o)
def plan(hw,yf,yr,rf,rr,bow=.0,n=18,m=14):
    """Closed rounded rectangle, point count fixed so rings can be lofted. Starts at front centre, goes round the right side."""
    P=[];hw_=hw
    for i in range(m): P.append((hw*i/m*(1-rf/hw) if hw>rf else 0,yf))
    for i in range(n): a=math.pi/2*i/n;P.append((hw-rf+rf*math.sin(a),yf-rf+rf*math.cos(a)))
    for i in range(m*2): t=i/(m*2);P.append((hw,yf-rf+(yr+rr-yf+rf)*t))
    for i in range(n): a=math.pi/2*i/n;P.append((hw-rr+rr*math.cos(a),yr+rr-rr*math.sin(a)))
    for i in range(m+1): P.append(((hw-rr)*(1-i/m),yr))
    R=[]
    for x,y in P: t=(y-yr)/(yf-yr);q=1-(2*t-1)**2;R.append((x+(bow*q if x>hw*.9 else bow*q*max(0,x/hw)),y+(.0 if 0<t<1 else 0)+(.045*(1-(x/hw)**2)*(1 if y>yf-rf*.5 else -1 if y<yr+rr*.5 else 0))))
    L=[(-x,y) for x,y in R[1:-1]][::-1];return np.array(R+L)
def lower(sp,mat):
    """Loft along Y. Section runs from under the sill, over the shoulder, to the centre of the deck."""
    yf,yr=sp["yf"],sp["yr"];E=[0,.006,.02,.045,.09,.15];ys=sorted(set([yr+e for e in E]+[yf-e for e in E]+list(np.linspace(yr+.22,yf-.22,46))));rows=[]
    for y in ys:
        w=interp(y,sp["width"]);e=min(y-yr,yf-y);rc=sp.get("corner",.15);k=(1-math.sqrt(max(0,1-min(1,e/rc)**0*(1-min(1,e/rc))**2)))*rc if e<rc else 0;w-=k
        t=interp(y,sp["top"]);b=sp["sill"]+(.10*max(0,1-e/.35) if e<.35 else 0);re=max(0,1-e/.07);t-=sp.get("nose",.035)*re*re;c=sp.get("crown",.022)*min(1,e/.25);z1=sp["crease"];h=lambda q:b+(t-b)*q
        S=[(0,b),(.55*w,b),(w-.10,b+.004),(w-.045,b+.016),(w-.020,b+.055),(w-.006,b+.13),(w,b+(z1-b)*.6),(w+.004,z1-.03),(w+.006,z1),(w-.004,z1+.014),(w-.010,z1+.05),(w-.020,z1+(t-z1)*.55),(w-.034,t-.060),(w-.050,t-.030),(w-.075,t-.010),(w-.115,t),(w*.72,t+c*.45),(w*.48,t+c*.8),(w*.24,t+c*.96),(0,t+c)]
        rows.append([(x,y,max(b,min(z,t+c))) for x,z in S]+[(-x,y,max(b,min(z,t+c))) for x,z in S[-2:0:-1]])
    P=np.array(rows);o=grid_obj("Lower",P,mat,True)
    bm=bmesh.new();bm.from_mesh(o.data);ed=[e for e in bm.edges if e.is_boundary];bmesh.ops.holes_fill(bm,edges=ed,sides=0);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(o.data);bm.free();return o
def upper(sp,mat):
    """Greenhouse: belt ring to roof ring with a little curvature, closed by a crowned roof."""
    g=sp["cab"];zb,zr=g["belt"],g["roof"];R=[];L=[0,.12,.26,.42,.58,.74,.86,.93,.97,1.]
    for q in L:
        e=q+.10*q*(1-q);p=plan(g["hw"]+(g["rhw"]-g["hw"])*e,g["yf"]+(g["ryf"]-g["yf"])*q,g["yr"]+(g["ryr"]-g["yr"])*q,g["rf"],g["rr"],g.get("bow",.02));z=zb+(zr-zb)*(q if q<.9 else .9+(q-.9)*.75);R.append(np.hstack([p,np.full((len(p),1),z)]))
    top=R[-1];c=top.mean(0);c[0]=0
    for s,d in((.975,.010),(.93,.020),(.82,.030),(.6,.038),(.3,.042),(.001,.043)): q=top.copy();q[:,0]*=s;q[:,1]=c[1]+(q[:,1]-c[1])*(1-(1-s)*.98);q[:,2]=top[:,2]+d;R.append(q)
    return grid_obj("Upper",np.array(R),mat,True)
def wheel(r,wd,rim,tire,steel,chrome,dark,style):
    """Axis along X. Outer face at +X."""
    q=r*.985;h=wd/2;rr=rim;pr=[(rr*.96,-h*.78),(rr*1.02,-h*.92),(rr+(r-rr)*.35,-h*1.02),(r*.93,-h*.93),(r*.975,-h*.80),(r*.995,-h*.52),(r,0),(r*.995,h*.52),(r*.975,h*.80),(r*.93,h*.93),(rr+(r-rr)*.35,h*1.02),(rr*1.02,h*.92),(rr*.96,h*.78)]
    t=lathe("Tyre",pr,tire,56,(0,0,0),(0,math.pi/2,0));tag(t,"Wheel")
    for k in(-.45,-.15,.15,.45): tag(lathe("Groove",[(r*.9945,h*k-.0035),(r*1.0015,h*k-.0035),(r*1.0015,h*k+.0035),(r*.9945,h*k+.0035)],dark,56,(0,0,0),(0,math.pi/2,0)),"Wheel")
    for i in range(44):
        a=TAU*i/44
        for s in(-1,1): tag(box("Lug",(.022,.0035,.010),dark,(s*h*.74,r*.985*math.sin(a),r*.985*math.cos(a)),(-a,0,0),0),"Wheel")
    R=rr;d=h*.80;prof=[(R*.99,d),(R*1.01,d+.004),(R*.965,d+.006),(R*.93,d-.004),(R*.88,d-.026),(R*.80,d-.034),(R*.62,d-.020),(R*.50,d-.010),(R*.40,d-.012),(R*.36,d-.018),(0,d-.018)];tag(lathe("Rim",prof,steel,48,(0,0,0),(0,math.pi/2,0)),"Wheel");tag(lathe("Barrel",[(R*.97,-h*.8),(R*.90,-h*.5),(R*.88,d-.03)],dark,40,(0,0,0),(0,math.pi/2,0)),"Wheel");tag(cyl("Drum",R*.72,.05,dark,(-.01,0,0),(0,math.pi/2,0),32,0),"Wheel")
    n=8 if style=="steel" else 6
    for i in range(n): a=TAU*(i+.5)/n;tag(box("Slot",(.006,R*.17,R*.085),dark,(d-.0255,R*.71*math.sin(a),R*.71*math.cos(a)),(-a,0,0),.006,2),"Wheel")
    for i in range(4 if r<.35 else 5 if r<.4 else 6): a=TAU*i/(4 if r<.35 else 5 if r<.4 else 6);tag(cyl("Nut",.0085,.014,chrome,(d-.010,R*.45*math.sin(a),R*.45*math.cos(a)),(0,math.pi/2,0),6,.001),"Wheel")
    tag(lathe("Cap",[(R*.30,d-.014),(R*.30,d+.006),(R*.27,d+.016),(R*.18,d+.022),(0,d+.024)],chrome,32,(0,0,0),(0,math.pi/2,0)),"Wheel")
def seat(x,y,z,mat,seam,w=.50,back=.60,head=True):
    """Cushion, back and bolsters as soft quilted blocks."""
    def pad(size,loc,rot,b): o=box("Pad",size,mat,loc,rot,0);s=o.modifiers.new("S","SUBSURF");s.levels=s.render_levels=0;bevel(o,b,4,60);return tag(o,"Body")
    pad((w,.50,.13),(x,y+.02,z),(.06,0,0),.045);pad((w*.30,.46,.05),(x-w*.335,y+.02,z+.065),(.06,0,0),.02);pad((w*.30,.46,.05),(x+w*.335,y+.02,z+.065),(.06,0,0),.02);pad((w,.11,back),(x,y-.25,z+back*.52),(.20,0,0),.045);pad((w*.28,.04,back*.8),(x-w*.34,y-.188,z+back*.52),(.20,0,0),.018);pad((w*.28,.04,back*.8),(x+w*.34,y-.188,z+back*.52),(.20,0,0),.018)
    for k in range(3): tag(box("Seam",(w*.36,.004,.006),seam,(x,y-.186-.01*k,z+back*(.28+.2*k)),(.20,0,0),0),"Body")
    if head: pad((w*.52,.085,.15),(x,y-.345,z+back+.10),(.14,0,0),.035);[tag(cyl("Post",.006,.10,seam,(x+s*.06,y-.325,z+back+.01),(.14,0,0),10,0),"Body") for s in(-1,1)]
def build(name):
    V=VEH[name];sp=V["spec"];reset();col=V["paint"]
    pa=material("Paint",col[0],col[1],.24,0,V.get("wear",.22),60,.55,.62);pb=material("PaintB",V.get("paint2",col)[0],V.get("paint2",col)[1],.26,0,V.get("wear",.22),60,.55,.62);rub=material("Rubber","#15161a","#33353a",.80,0,.25,500,.4);ch=material("Chrome","#a4a7ab","#d8dadd",.20,.95,.35,900,.5,.45);dk=material("Dark","#101215","#1c1f23",.88,0,.1,300,.5);ti=material("Tyre","#1a1a1b","#4a443c",.90,0,.35,420,.5,.95);st=material("Steel",V.get("rim",("#8d9096","#6a5443"))[0],V.get("rim",("#8d9096","#6a5443"))[1],.42,.45,.5,300,.7,.7);cl=material("Cloth",V["cloth"][0],V["cloth"][1],.92,0,.3,1400,.6);da=material("Dash",V.get("dash",("#1d1b1a","#3c3733"))[0],V.get("dash",("#1d1b1a","#3c3733"))[1],.62,0,.3,900,.6);am=material("Amber","#b8560f","#d0741f",.25,0,0,200,.3);red=material("RedLens","#6d0d0b","#8d1a14",.18,0,0,200,.3);wh=material("WhiteLens","#b9bcbd","#d2d4d4",.15,.3,0,200,.3);car=material("Carpet","#1f1d1b","#37332e",.97,0,.3,1200,.7)
    extra=dict(pa=pa,pb=pb,rub=rub,ch=ch,dk=dk,cl=cl,da=da,am=am,red=red,wh=wh,st=st,car=car);glass=[]
    lo=lower(sp,pa);up=upper(sp,V.get("roofmat")=="b" and pb or pa);ref_lo,ref_up=dup(lo,"RefLo"),dup(up,"RefUp")
    for r in(ref_lo,ref_up): bpy.context.view_layer.objects.active=r;bpy.ops.object.select_all(action="DESELECT");r.select_set(True);bpy.ops.object.shade_smooth()
    g=sp["cab"]
    # hollow cabin: open the deck under the greenhouse, give both shells thickness
    in_=max(.055,g["rf"]*.32);fr_,re_=max(.06,g["rf"]*.52),max(.07,g["rr"]*.52);cab=prism("Cabin",[(g["yr"]+re_,sp["sill"]+.055),(g["yf"]-fr_,sp["sill"]+.055),(g["yf"]-fr_,3),(g["yr"]+re_,3)],"x",-g["hw"]+in_,g["hw"]-in_,0);boolean(lo,[cab]);kill(cab);solid(up,.028,-1);apply(up)
    # wheel arches
    for y in V["axles"]:
        for s in(-1,1):
            r=V["r"]+sp.get("archgap",.045);c=cyl("Arch",r,.34,dk,(s*(V["track"]+.02),y,V["r"]+.005),(0,math.pi/2,0),56,0);c2=box("ArchLow",(.34,r*2,.4),dk,(s*(V["track"]+.02),y,V["r"]-.195),(0,0,0),0);boolean(lo,[c,c2]);kill(c,c2)
            x=interp(y,sp["width"]);a0,a1=math.radians(-24),math.radians(204);path=[(s*(x+.002),y+(r+.004)*math.cos(a),V["r"]+.005+(r+.004)*math.sin(a)) for a in np.linspace(a0,a1,30) if V["r"]+(r)*math.sin(a)>sp["sill"]+.02];tag(sweep("Lip",path,rect(.016,.022,.35),pa,False,(s,0,0)),"Body")
            a0=math.asin(max(-1,min(1,(sp["sill"]+.03-V["r"])/r)));arc=np.linspace(a0,math.pi-a0,26);tag(grid_obj("Well",np.array([[(s*(V["track"]+q),y+r*.99*math.cos(a),V["r"]+.005+r*.99*math.sin(a)) for a in arc] for q in(-.20,.115)]),dk),"Body")
    gap=.0032;ins=.030;cut=[]
    # doors
    for side,s in(("L",-1),("R",1)):
        for pos,d in V["doors"].items():
            P=d["poly"];x0,x1=(s*.45,s*1.6);pr=prism("DoorIn",shrink(P,gap/2),"x",min(x0,x1),max(x0,x1),.03);a,b=dup(lo,"DL"),dup(up,"DU");boolean(a,[pr],"INTERSECT");boolean(b,[pr],"INTERSECT");kill(pr)
            # a door is a skin with a folded edge, not the whole sill box
            bm=bmesh.new();bm.from_mesh(a.data);bmesh.ops.delete(bm,geom=[f for f in bm.faces if abs(f.calc_center_median().x)<interp(f.calc_center_median().y,sp["width"])-.062],context="FACES");bm.to_mesh(a.data);bm.free()
            W=d.get("win")
            if W:
                w=prism("Win",W,"x",min(x0,x1),max(x0,x1),.035);gl=dup(ref_up,"Glass");boolean(b,[w]);boolean(gl,[w],"INTERSECT");bm=bmesh.new();bm.from_mesh(gl.data);bmesh.ops.delete(bm,geom=[f for f in bm.faces if f.calc_center_median().x*s<.3 or f.normal.x*s<.5],context="FACES");[setattr(v_,"co",v_.co-Vector((s*.012,0,0))) for v_ in bm.verts];bm.to_mesh(gl.data);bm.free();gl.name=f"Glass_Door{pos}{side}";glass.append(gl);kill(w)
                hw=lambda y,z:g["hw"]+(g["rhw"]-g["hw"])*((z-g["belt"])/(g["roof"]-g["belt"]))
                tag(sweep("Seal",[(s*(hw(y,z)+.004),y,z) for y,z in shrink(W,-.004)],rect(.012,.007,.4),rub,True,(s,0,0)),"Door"+pos+side)
            zone=V.get("zone")
            if zone:
                for o_ in(a,b):
                    o_.data.materials.append(pb);ib=len(o_.data.materials)-1
                    for p in o_.data.polygons:
                        if zone(p.center): p.material_index=ib
            smooth_from(a,ref_lo);smooth_from(b,ref_up);tag(a,"Door"+pos+side);tag(b,"Door"+pos+side);hx=interp(d["hinge"],sp["width"])
            ys=[p[0] for p in P];y0,y1=max(ys),min(ys);zb=min(p[1] for p in P);zt=g["belt"]
            tr=prism("Trim",shrink([p for p in [(y0,zb),(y0,zt),(y1,zt),(y1,zb)]] if pos=="F" else [(y0,zb),(y0,zt),(y1,zt),(y1,zb+.28),(y1+.25,zb)],.035),"x",s*(hx-.060),s*(hx-.085),.05);tr.data.materials.append(da);tag(tr,"Door"+pos+side);tag(box("Arm",(.055,.34,.045),da,(s*(hx-.105),(y0+y1)/2-.02,zt-.17),(0,0,0),.014,3),"Door"+pos+side);tag(box("Insert",(.008,abs(y0-y1)-.22,.15),cl,(s*(hx-.087),(y0+y1)/2,zt-.09),(0,0,0),.004),"Door"+pos+side);tag(cyl("Crank",.007,.02,ch,(s*(hx-.098),(y0+y1)/2+.12,zt-.26),(0,math.pi/2,0),12,.001),"Door"+pos+side);tag(box("CrankArm",(.007,.075,.012),ch,(s*(hx-.108),(y0+y1)/2+.09,zt-.25),(.3,0,0),.003),"Door"+pos+side)
            hz=sp["crease"]+.075;tag(box("Cup",(.008,.125,.040),dk,(s*(hx-.008),y1+.115,hz),(0,0,0),.003),"Door"+pos+side);tag(box("Handle",(.020,.118,.020),ch,(s*(hx+.008),y1+.115,hz+.006),(0,0,0),.006,3),"Door"+pos+side);tag(cyl("Key",.007,.006,ch,(s*(hx-.003),y1+.035,hz),(0,math.pi/2,0),14,.001),"Door"+pos+side)
            if V.get("strip",1): tag(box("Strip",(.012,abs(y0-y1)-.012,.028),rub,(s*(hx+.007),(y0+y1)/2,sp["crease"]-.075),(0,0,0),.004),"Door"+pos+side);tag(box("StripChrome",(.006,abs(y0-y1)-.012,.007),ch,(s*(hx+.0135),(y0+y1)/2,sp["crease"]-.075),(0,0,0),.0015),"Door"+pos+side)
            if pos=="F":
                m=Vector((s*(hx+.085),y0-.17,zt+.075));bx=box("MirrorCase",(.155,.060,.100) if g["roof"]<1.8 else (.15,.06,.24),dk,m,(0,0,s*-.12),.018,4);tag(bx,"Door"+pos+side);tag(box("MirrorGlass",(.130,.004,.078) if g["roof"]<1.8 else (.125,.004,.21),ch,m+Vector((0,-.031,0)),(0,0,s*-.12),.002),"Door"+pos+side);tag(sweep("MirrorArm",[(s*(hx-.03),y0-.15,zt+.012),(s*(hx+.02),y0-.155,zt+.03),tuple(m-Vector((s*.03,0,.03)))],rect(.022,.016,.4),dk,False,(0,1,0)),"Door"+pos+side)
            cut.append(prism("DoorOut",P,"x",min(x0,x1),max(x0,x1),.032))
    # fixed glass
    def pane(poly,axis,a,b,nm,keep,r=.05):
        w=prism(nm,poly,axis,a,b,r);gl=dup(ref_up,nm);boolean(gl,[w],"INTERSECT");bm=bmesh.new();bm.from_mesh(gl.data);bmesh.ops.delete(bm,geom=[f for f in bm.faces if not keep(f.calc_center_median(),f.normal)],context="FACES");[setattr(v_,"co",v_.co-v_.normal*.010) for v_ in bm.verts];bm.to_mesh(gl.data);bm.free();gl.name="Glass_Body";glass.append(gl);return w
    mid=(g["yf"]+g["yr"])/2;cut_u=list(cut)
    if g.get("shield"): cut_u.append(pane(g["shield"],"y",mid,g["yf"]+.4,"Shield",lambda c,n:c.y>mid+.15 and n.y>.25 and abs(n.x)<.6 and abs(n.z)<.95))
    if g.get("rearglass"): cut_u.append(pane(g["rearglass"],"y",g["yr"]-.4,mid,"Backlight",lambda c,n:c.y<mid-.1 and n.y<-.2 and abs(n.x)<.6 and abs(n.z)<.95))
    for W in g.get("sides",[]):
        for s in(-1,1): cut_u.append(pane(W,"x",min(s*.4,s*1.7),max(s*.4,s*1.7),"Side",lambda c,n,s=s:c.x*s>.3 and n.x*s>.5,.045))
    for extra_cut in V.get("cuts",lambda:[])(): cut_u.append(extra_cut);cut.append(extra_cut)
    boolean(lo,cut);boolean(up,cut_u)
    zone=V.get("zone")
    if zone:
        for o in(lo,up):
            k=[m.name.split(".")[0] for m in o.data.materials]
            if "PaintB" not in k: o.data.materials.append(pb)
            ib=[m.name.split(".")[0] for m in o.data.materials].index("PaintB")
            for p in o.data.polygons:
                if zone(p.center): p.material_index=ib
    smooth_from(lo,ref_lo);smooth_from(up,ref_up);tag(lo,"Body");tag(up,"Body");kill(*set(cut+cut_u))
    # floor, tunnel, shelf, headlining
    L=g["yf"]-g["yr"];tag(box("Floor",(g["hw"]*2-.12,L-.12,.02),car,(0,mid,sp["sill"]+.066),(0,0,0),0),"Body");tag(box("Tunnel",(.24,L-.5,.12),car,(0,mid+.1,sp["sill"]+.125),(0,0,0),.04,4),"Body");tag(box("Under",(g["hw"]*1.7,sp["yf"]-sp["yr"]-.5,.05),dk,(0,(sp["yf"]+sp["yr"])/2,sp["sill"]-.01),(0,0,0),.01),"Body")
    V["detail"](V,sp,extra)
    if name=="Taxi": tag(box("Meter",(.125,.060,.062),dk,(.20,.80,.935),(0,0,0),.006,3),"Body");tag(box("MeterFoot",(.05,.03,.05),dk,(.20,.81,.89),(0,0,0),.003),"Body")
    wheel(V["r"],V.get("tw",.175),V["r"]*.60,ti,st,ch,dk,V.get("style","steel"))
    # steering wheel, centred on its own socket
    for o_ in(sweep("Rim",[(.185*math.cos(a),0,.185*math.sin(a)) for a in np.linspace(0,TAU,41)[:-1]],disc(.0115,8),da,True,(0,1,0)),box("Spoke",(.34,.014,.030),da,(0,.004,-.012),(0,0,0),.005,3),box("SpokeB",(.030,.014,.17),da,(0,.004,-.09),(0,0,0),.005,3),cyl("Boss",.050,.030,da,(0,.006,-.006),(math.pi/2,0,0),28,.006),cyl("Column",.022,.26,dk,(0,.14,-.006),(math.pi/2,0,0),16,.002)): tag(o_,"Steering")
    kill(ref_lo,ref_up);done(name,V,glass)
def slim(c,k):
    """Fewer triangles, same shading: normals come from the full part."""
    ref=dup(c,"Ref");m=c.modifiers.new("D","DECIMATE");m.ratio=k;m=c.modifiers.new("N","DATA_TRANSFER");m.object=ref;m.use_loop_data=True;m.data_types_loops={"CUSTOM_NORMAL"};m.loop_mapping="POLYINTERP_NEAREST";apply(c);kill(ref)
def done(name,V,glass):
    sc=bpy.context.scene;obs=[o for o in sc.objects if o.type=="MESH" and o not in glass];os.makedirs(OUT,exist_ok=True);os.makedirs(PIC,exist_ok=True);bpy.ops.wm.save_as_mainfile(filepath=f"{HERE}/{name}.blend",compress=True)
    for o in obs: apply(o);at=o.data.attributes.new("part","INT","FACE");at.data.foreach_set("value",[int(o.get("part",0))]*len(o.data.polygons))
    gtmp=[];
    for g_ in glass: sc.collection.objects.unlink(g_) if g_.name in sc.collection.objects else None;gtmp.append(g_)
    o=bake(name,obs,V.get("size",2048));[sc.collection.objects.link(g_) for g_ in gtmp]
    res=[]
    for i,p in enumerate(PARTS):
        a=np.empty(len(o.data.polygons),int);o.data.attributes["part"].data.foreach_get("value",a)
        if not (a==i).any(): continue
        c=dup(o,p);bm=bmesh.new();bm.from_mesh(c.data);ly=bm.faces.layers.int["part"];bmesh.ops.delete(bm,geom=[f for f in bm.faces if f[ly]!=i],context="FACES");piv=Vector(V["pivots"].get(p,(0,0,0)));bm.to_mesh(c.data);bm.free();p=="Wheel" and slim(c,.55);p=="Body" and len(c.data.polygons)>45000 and slim(c,.75);res.append((c,piv))
    for g_ in gtmp: g_.data.materials.clear()
    byn={}
    for g_ in gtmp: byn.setdefault(g_.name.split(".")[0],[]).append(g_)
    for n,l in byn.items():
        bpy.ops.object.select_all(action="DESELECT")
        for q in l: q.select_set(True)
        bpy.context.view_layer.objects.active=l[0]
        if len(l)>1: bpy.ops.object.join()
        l[0].name=n;bpy.ops.object.shade_smooth();res.append((l[0],Vector(V["pivots"].get(n.replace("Glass_",""),(0,0,0)))))
    # far version: everything in one piece, a few thousand triangles
    far=dup(o,"Far");bm=bmesh.new();bm.from_mesh(far.data);ly=bm.faces.layers.int["part"];w=[f for f in bm.faces if f[ly]==PARTS.index("Wheel")];bmesh.ops.delete(bm,geom=[f for f in bm.faces if f[ly]==PARTS.index("Steering")],context="FACES");w=[f for f in bm.faces if f[ly]==PARTS.index("Wheel")];geo=list({v for f in w for v in f.verts}|{e for f in w for e in f.edges}|set(w))
    for y in V["axles"]:
        for s in(-1,1):
            d=bmesh.ops.duplicate(bm,geom=geo)["geom"];vs=[v for v in d if isinstance(v,bmesh.types.BMVert)]
            if s<0: bmesh.ops.rotate(bm,cent=(0,0,0),matrix=Matrix.Rotation(math.pi,3,"Z"),verts=vs)
            bmesh.ops.translate(bm,vec=(s*V["track"],y,V["r"]),verts=vs)
    bmesh.ops.delete(bm,geom=w,context="FACES");bm.to_mesh(far.data);bm.free();n=sum(len(p.vertices)-2 for p in far.data.polygons);md=dup(far,"Mid");m=md.modifiers.new("D","DECIMATE");m.ratio=V.get("mid",13000)/n;apply(md);res.append((md,Vector()));whole=dup(far,"Whole");m=far.modifiers.new("D","DECIMATE");m.ratio=V.get("far",1700)/n;apply(far);res.append((far,Vector()))
    # thinned panels keep the shading of the full ones
    for q in(md,far): m=q.modifiers.new("N","DATA_TRANSFER");m.object=whole;m.use_loop_data=True;m.data_types_loops={"CUSTOM_NORMAL"};m.loop_mapping="POLYINTERP_NEAREST";apply(q)
    # far away the windows are simply dark: panes take a texel of the tyre
    a=np.empty(len(o.data.polygons),int);o.data.attributes["part"].data.foreach_get("value",a);uv=o.data.uv_layers.active.data;wp=[o.data.polygons[i] for i in np.where(a==PARTS.index("Wheel"))[0]];tp=max(wp,key=lambda p:p.area if (Vector((p.center.y,p.center.z))).length>V["r"]*.8 else 0);tu=sum((Vector(uv[l].uv) for l in tp.loop_indices),Vector((0,0)))/len(tp.loop_indices)
    panes=[]
    for g_ in [c for c,_ in res if c.name.startswith("Glass")]:
        q=dup(g_,"Pane");u=q.data.uv_layers.get(o.data.uv_layers.active.name) or q.data.uv_layers.new(name=o.data.uv_layers.active.name);q.data.uv_layers.active=u;[setattr(l,"uv",tu) for l in u.data];panes.append(q)
    bpy.ops.object.select_all(action="DESELECT")
    for q in panes: q.select_set(True)
    far.select_set(True);bpy.context.view_layer.objects.active=far;bpy.ops.object.join()
    kill(o,whole)
    FL=Matrix.Scale(-1,4,(1,0,0)) if FLIP else Matrix()
    for c,piv in res:
        if c.name not in("Steering","Wheel"): c.data.transform(Matrix.Translation(-piv))
        c.data.transform(FL);FLIP and c.data.flip_normals();c["tris"]=sum(len(p.vertices)-2 for p in c.data.polygons)
    bpy.ops.object.select_all(action="DESELECT")
    for c,_ in res: c.select_set(True)
    for a_ in [x for x in bpy.data.objects if x.type=="MESH" and x not in [r[0] for r in res]]: kill(a_)
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx",use_selection=True,object_types={"MESH"},apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",bake_space_transform=True,mesh_smooth_type="FACE",use_mesh_modifiers=True,add_leaf_bones=False,path_mode="STRIP")
    print("CAR",name,{c.name:c["tris"] for c,_ in res},flush=True)
    for c,piv in res:
        c.data.transform(FL);FLIP and c.data.flip_normals();c.location=piv
    w=next(c for c,_ in res if c.name=="Wheel")
    for y in V["axles"]:
        for s in(-1,1): k=w.copy();bpy.context.collection.objects.link(k);k.location=(s*V["track"],y,V["r"]);k.rotation_euler=(0,0,0 if s>0 else math.pi)
    [setattr(c,"hide_render",True) for c,_ in res if c.name in("Far","Mid")];w.hide_render=True;show(name)
def bake(name,obs,size):
    """kit.finish without the per-prop naming: join, unwrap once, bake colour and surface."""
    sc=bpy.context.scene;bpy.ops.object.select_all(action="DESELECT")
    for o in obs: o.select_set(True)
    bpy.context.view_layer.objects.active=obs[0];bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);bpy.ops.object.join();o=bpy.context.view_layer.objects.active
    bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]);bm.to_mesh(o.data);bm.free()
    bpy.ops.object.mode_set(mode="EDIT");bpy.ops.mesh.select_all(action="SELECT");bpy.ops.uv.smart_project(angle_limit=math.radians(66),island_margin=.0015,area_weight=.2);bpy.ops.uv.average_islands_scale();bpy.ops.uv.pack_islands(margin=.0015);bpy.ops.object.mode_set(mode="OBJECT")
    sc.render.engine="CYCLES";sc.cycles.device="CPU";sc.cycles.samples=8;sc.render.bake.margin=5
    for kind,sz in(("paint",size),("surface",size//2)):
        im=bpy.data.images.new(f"{name}_{kind}",sz,sz,float_buffer=kind=="surface");im.colorspace_settings.name="sRGB" if kind=="paint" else "Non-Color"
        for mt in o.data.materials:
            nt=mt.node_tree;nt.links.new(nt.nodes[mt[kind]].outputs["Result" if kind=="paint" else 0],nt.nodes[mt["em"]].inputs["Color"]);t=nt.nodes.get("Bake") or nt.nodes.new("ShaderNodeTexImage");t.name="Bake";t.image=im;nt.nodes.active=t
        bpy.ops.object.bake(type="EMIT")
        if kind=="paint": im.filepath_raw=f"{OUT}/{name}_Base.png";im.file_format="PNG";im.save()
        else:
            p=np.empty(sz*sz*4,"f4");im.pixels.foreach_get(p);p=p.reshape(-1,4);q=np.stack([p[:,1],p[:,2],p[:,1]*0,1-p[:,0]],1).clip(0,1);s=bpy.data.images.new(f"{name}_ms",sz,sz,alpha=True);s.colorspace_settings.name="Non-Color";s.pixels.foreach_set(q.astype("f4").ravel());s.filepath_raw=f"{OUT}/{name}_Surface.png";s.file_format="PNG";s.save()
    k=o.data.materials[0];o.data.materials.clear();o.data.materials.append(k);o.data.polygons.foreach_set("material_index",[0]*len(o.data.polygons));return o
def show(name):
    sc=bpy.context.scene;sc.cycles.samples=32;sc.cycles.use_denoising=True;sc.render.resolution_x,sc.render.resolution_y=900,560;w=bpy.data.worlds.new("W");sc.world=w;w.use_nodes=True;nt=w.node_tree;bg=nt.nodes["Background"];sky=nt.nodes.new("ShaderNodeTexSky");sky.sun_elevation=.6;sky.sun_rotation=2.4;sky.sun_disc=False;nt.links.new(sky.outputs[0],bg.inputs[0]);bg.inputs[1].default_value=.22;sc.view_settings.view_transform="AgX"
    m=bpy.data.materials.new("Show");m.use_nodes=True;n=m.node_tree;b=n.nodes["Principled BSDF"];i=n.nodes.new("ShaderNodeTexImage");i.image=bpy.data.images.load(f"{OUT}/{name}_Base.png");j=n.nodes.new("ShaderNodeTexImage");j.image=bpy.data.images.load(f"{OUT}/{name}_Surface.png");j.image.colorspace_settings.name="Non-Color";se=n.nodes.new("ShaderNodeSeparateColor");iv=n.nodes.new("ShaderNodeInvert");n.links.new(i.outputs[0],b.inputs["Base Color"]);n.links.new(j.outputs[0],se.inputs[0]);n.links.new(se.outputs[0],b.inputs["Metallic"]);n.links.new(j.outputs[1],iv.inputs["Color"]);n.links.new(iv.outputs[0],b.inputs["Roughness"])
    gm=bpy.data.materials.new("GlassShow");gm.use_nodes=True;gb=gm.node_tree.nodes["Principled BSDF"];gb.inputs["Base Color"].default_value=(.05,.07,.07,1);gb.inputs["Roughness"].default_value=.04;gb.inputs["Alpha"].default_value=.32
    for o in sc.objects:
        if o.type=="MESH": o.data.materials.clear();o.data.materials.append(gm if o.name.startswith("Glass") else m)
    bpy.ops.mesh.primitive_plane_add(size=40);fl=bpy.data.materials.new("Floor");fl.use_nodes=True;fl.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value=(.16,.155,.15,1);bpy.context.object.data.materials.append(fl);li=bpy.data.lights.new("K","SUN");li.energy=2.6;li.angle=.03;lo=bpy.data.objects.new("K",li);sc.collection.objects.link(lo);lo.rotation_euler=(.8,.1,2.2);cam=bpy.data.cameras.new("C");cam.lens=62;co=bpy.data.objects.new("C",cam);sc.collection.objects.link(co);sc.camera=co;Lh=VEH[name]["spec"]["yf"]
    for k,(v,t,d) in enumerate((((1.0,1.5,.42),(0,0,.62),3.35),((-1,.0,.16),(0,0,.68),3.3),((-.9,-1.5,.5),(0,0,.62),3.35),((.0,-.12,.06),(-.1,.8,.95),.0))):
        if d==0: co.location=(-.38,-.52,1.22);co.rotation_euler=(Vector((.10,1,-.22))).to_track_quat("-Z","Y").to_euler();cam.lens=22
        else: v=Vector(v).normalized();co.location=Vector(t)+v*Lh*d;co.rotation_euler=(-v).to_track_quat("-Z","Y").to_euler()
        sc.render.filepath=f"{PIC}/car_{name}_{k}.png";bpy.ops.render.render(write_still=True)
def front_lamps(V,sp,e,round_,x,z,y,amber=True):
    for s in(-1,1):
        if round_:
            tag(lathe("Bowl",[(.0,-.050),(.055,-.040),(.083,-.012),(.088,.004),(.096,.010),(.100,.006),(.100,-.012)],e["ch"],40,(s*x,y,z),(-math.pi/2,0,0)),"Body");tag(lathe("Lens",[(.0,.012),(.045,.010),(.080,.004),(.086,-.002)],e["wh"],40,(s*x,y,z),(-math.pi/2,0,0)),"Body")
        else:
            tag(box("Bowl",(.245,.05,.135),e["ch"],(s*x,y-.012,z),(0,0,0),.014,3),"Body");tag(box("Lens",(.225,.02,.115),e["wh"],(s*x,y+.012,z),(0,0,0),.010,3),"Body");[tag(box("Flute",(.0025,.003,.105),e["ch"],(s*x+i*.018,y+.0225,z),(0,0,0),0),"Body") for i in range(-5,6)]
        if amber: tag(box("Ind",(.085,.03,.062),e["am"],(s*(x+(.0 if round_ else .165)),y-.004,z-(.135 if round_ else 0)),(0,0,0),.008,3),"Body")
def sedan_detail(V,sp,e):
    yf,yr=sp["yf"],sp["yr"];B=lambda *a,**k:tag(box(*a,**k),"Body")
    # grille with real slats between two lamps
    B("GrilleBox",(1.22,.05,.165),e["dk"],(0,yf-.004,.625),b=.006);[B("Slat",(1.18,.012,.0065),e["ch"] if i in(0,8) else e["rub"],(0,yf+.024,.556+i*.0172),b=.0015) for i in range(9)];[B("Rib",(.006,.014,.145),e["rub"],(-.56+i*.14,yf+.020,.625),b=0) for i in range(9)];B("Badge",(.070,.006,.042),e["ch"],(0,yf+.033,.625),b=.004,seg=3)
    front_lamps(V,sp,e,V.get("round",0),.66,.628,yf+.002,False);[B("Ind",(.17,.03,.050),e["am"],(s*.62,yf+.012,.500),b=.008,seg=3) for s in(-1,1)];B("LowerPanel",(1.55,.03,.09),e["dk"],(0,yf-.01,.345),b=.01)
    for y,s0 in((yf,1),(yr,-1)):      # bumpers: pressed blade wrapping the corner, rubber insert, overriders
        hw=.905;p=[(-hw,y-s0*.42),(-hw-.004,y-s0*.16),(-hw+.035,y-s0*.045),(-hw+.14,y+s0*.030),(-.45,y+s0*.060),(0,y+s0*.070),(.45,y+s0*.060),(hw-.14,y+s0*.030),(hw-.035,y-s0*.045),(hw+.004,y-s0*.16),(hw,y-s0*.42)];q_=np.array(p);d_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q_,axis=0),axis=1))];from_=np.linspace(0,d_[-1],46);p=[(float(np.interp(t,d_,q_[:,0])),float(np.interp(t,d_,q_[:,1]))) for t in from_]
        for _ in range(3): p=[p[0]]+[tuple((np.array(p[i-1])+2*np.array(p[i])+np.array(p[i+1]))/4) for i in range(1,len(p)-1)]+[p[-1]]
        zz=V.get('bz',.425);P=[(x,q,zz) for x,q in p];tag(sweep("Blade",P,[(-.020,-.062),(.008,-.064),(.022,-.040),(.026,0),(.022,.040),(.008,.064),(-.020,.062)] if s0<0 else [(.020,-.062),(-.008,-.064),(-.022,-.040),(-.026,0),(-.022,.040),(-.008,.064),(.020,.062)],e["ch"],False,(0,0,1)),"Body");tag(sweep("Insert",[(x,q+s0*.0265,zz) for x,q in p if abs(x)<hw-.16],rect(.012,.036,.3),e["rub"],False,(0,0,1)),"Body");[B("Over",(.055,.050,.150),e["rub"],(s*.46,y+s0*.092,.430),b=.016,seg=3) for s in(-1,1)]
    # rear: three-colour lamps, plate lamp, boot lid seam
    for s in(-1,1):
        B("TailBox",(.335,.03,.150),e["ch"],(s*.655,yr+.004,.640),b=.008,seg=3)
        for x,w,m in((.755,.105,"am"),(.645,.100,"red"),(.545,.085,"wh")): B("Tail",(w,.022,.128),e[m],(s*x,yr-.014,.640),b=.008,seg=3);[B("TailRib",(w-.01,.004,.003),e[m],(s*x,yr-.026,.596+i*.018),b=0) for i in range(6)]
    B("PlateRecess",(.62,.012,.155),e["dk"],(0,yr-.002,.615),b=.005);B("PlateLamp",(.12,.03,.018),e["ch"],(0,yr-.020,.702),b=.004);B("BootLock",(.03,.012,.03),e["ch"],(0,yr-.010,.765),b=.006,seg=3)
    z=lambda y:interp(y,sp["top"]);cw=lambda x:.022*(1-(x/.9)**2)
    for y0,y1,hw in((1.08,yf-.10,.735),(yr+.10,-1.50,.72)):   # shut lines of bonnet and boot
        P=[(-hw,y0),(-hw,y1),(hw,y1),(hw,y0)]
        for a,b in zip(P,P[1:]+P[:1]): n=12;tag(sweep("Shut",[(a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t,z(a[1]+(b[1]-a[1])*t)+.022*min(1,(yf-abs(a[1]+(b[1]-a[1])*t))/.25)*(1-(abs(a[0]+(b[0]-a[0])*t)/.9)**2.2)+.0006) for t in np.linspace(0,1,n)],rect(.006,.0016,.2),e["dk"],False,(0,0,1)),"Body")
    for s in(-1,1): tag(sweep("Crease",[(s*(.40-.03*t),1.10+(yf-.16-1.10)*t,z(1.10+(yf-.16-1.10)*t)+.0195) for t in np.linspace(0,1,10)],[(-.016,-.002),(0,.005),(.016,-.002)],e["pa"],False,(0,0,1)),"Body");B("SideStripF",(.012,.60,.028),e["rub"],(s*.897,1.95,sp["crease"]-.075),b=.004);B("SideStripR",(.012,.42,.028),e["rub"],(s*.893,-1.965,sp["crease"]-.075),b=.004)
    [B("Vent",(.10,.012,.004),e["dk"],(-.45+i*.13,1.075,.862),b=0) for i in range(8)]
    for s in(-1,1): tag(sweep("Wiper",[(s*.40-.02,1.045,.868),(s*.40-.18,1.010,.885),(s*.40-.40,.985,.900)],rect(.010,.008,.3),e["dk"],False,(0,0,1)),"Body")
    tag(cyl("Exhaust",.022,.16,e["st"],(-.52,yr-.02,.235),(math.pi/2,0,0),16,.002),"Body");tag(cyl("Cap",.055,.008,e["pa"],(.905,-1.72,.72),(0,math.pi/2,0),28,.002),"Body");tag(cyl("Aerial",.0022,.62,e["ch"],(-.74,1.28,1.15),(.0,-.12,0),8,0),"Body")
    cabin(V,sp,e,.86,.84)
def cabin(V,sp,e,yd,zd,rear=True,hw=None):
    """Dashboard, pedals, console, seats."""
    B=lambda *a,**k:tag(box(*a,**k),"Body");hw=hw or sp["cab"]["hw"]-.07;z=zd
    B("Dash",(hw*2,.30,.15),e["da"],(0,yd+.05,z-.03),b=.035,seg=4);B("DashLow",(hw*2,.18,.18),e["da"],(0,yd+.09,z-.17),b=.03,seg=3);B("Binnacle",(.44,.20,.075),e["da"],(-.40,yd-.03,z+.07),(.10,0,0),b=.022,seg=4);B("Dials",(.38,.006,.105),e["dk"],(-.40,yd-.118,z+.030),(.16,0,0),b=.004);[tag(lathe("Dial",[(.034,-.002),(.038,.002),(.041,-.002)],e["ch"],28,(-.40+x,yd-.122,z+.031),(math.pi/2+.16,0,0)),"Body") for x in(-.11,0,.11)];B("Radio",(.19,.012,.055),e["dk"],(.02,yd-.107,z-.055),b=.004);[tag(cyl("Knob",.010,.018,e["ch"],(.02+s*.075,yd-.118,z-.055),(math.pi/2,0,0),16,.002),"Body") for s in(-1,1)];[B("VentGrille",(.11,.012,.045),e["dk"],(x,yd-.104,z+.006),b=.004) for x in(-.70*hw/.76,.16,.68*hw/.76)];B("Glovebox",(.38,.012,.10),e["da"],(.46,yd-.106,z-.045),b=.008,seg=3);B("GloveLatch",(.03,.012,.012),e["ch"],(.46,yd-.114,z-.005),b=.003)
    f=sp["sill"]+.08;tag(sweep("Gear",[(0,yd-.42,f+.10),(0,yd-.44,f+.22),(0,yd-.47,f+.33)],disc(.007,8),e["ch"],False,(0,1,0)),"Body");tag(lathe("Knob",[(0,.0),(.018,.006),(.024,.022),(.018,.038),(0,.044)],e["da"],20,(0,yd-.475,f+.32)),"Body");tag(lathe("Boot",[(.055,0),(.045,.03),(.018,.085)],e["rub"],20,(0,yd-.42,f+.08)),"Body");tag(box("Brake",(.028,.24,.030),e["dk"],(.0,yd-.78,f+.14),(.35,0,0),.01,3),"Body");[B("Pedal",(.055,.012,.075),e["rub"],(-.40+x,yd-.02,f+.10),(.5,0,0),b=.004) for x in(-.13,0,.13)]
    sy=V.get("seatz",.50)-.045
    for s in(-1,1): seat(s*.40,.32-.02,sy,e["cl"],e["dk"])
    if rear: seat(0,-.68-.02,sy,e["cl"],e["dk"],1.34,.56,False);B("Shelf",(hw*1.8,.34,.02),e["da"],(0,sp["cab"]["yr"]+.24,sp["cab"]["belt"]-.02),b=.004)
    r=sp["cab"]["roof"];B("Mirror",(.20,.028,.055),e["dk"],(0,sp["cab"]["ryf"]+.045,r-.10),b=.012,seg=3);B("MirrorG",(.185,.004,.044),e["ch"],(0,sp["cab"]["ryf"]+.030,r-.10),b=.002);[B("Visor",(.38,.13,.016),e["cl"],(s*.33,sp["cab"]["ryf"]-.07,r-.045),(-.25,0,0),b=.006) for s in(-1,1)]
SED=dict(yf=2.21,yr=-2.20,sill=.235,crease=.665,width=[(-2.20,.845),(-1.9,.872),(-1.0,.892),(.5,.895),(1.6,.885),(2.0,.868),(2.21,.845)],top=[(-2.20,.800),(-1.9,.822),(-1.5,.835),(1.1,.845),(1.6,.815),(2.0,.765),(2.21,.725)],corner=.13,
 cab=dict(belt=.815,roof=1.435,hw=.800,rhw=.640,yf=1.10,ryf=.56,yr=-1.52,ryr=-.98,rf=.10,rr=.12,bow=.014,shield=[(-.690,.875),(.690,.875),(.562,1.375),(-.562,1.375)],rearglass=[(-.660,.885),(.660,.885),(.548,1.358),(-.548,1.358)],sides=[[(-1.045,.880),(-1.250,.880),(-1.060,1.215),(-1.025,1.215)]]))
SD={"F":dict(poly=[(.895,.285),(.895,.815),(.875,.84),(.505,1.380),(-.055,1.396),(-.055,.285)],hinge=.88,win=[(.765,.875),(.460,1.328),(-.005,1.342),(-.005,.875)]),"R":dict(poly=[(-.075,.285),(-.075,1.396),(-.690,1.388),(-1.000,1.285),(-1.000,.790),(-.960,.655),(-.865,.500),(-.800,.285)],hinge=-.10,win=[(-.130,.875),(-.130,1.342),(-.680,1.334),(-.950,1.240),(-.950,.875)])}
def bumper(e,hw,y,s0,z,h=.062,d=.07,mat="st",over=True):
    p=[(-hw,y-s0*.34),(-hw-.003,y-s0*.14),(-hw+.04,y-s0*.03),(-hw+.16,y+s0*d*.6),(0,y+s0*d),(hw-.16,y+s0*d*.6),(hw-.04,y-s0*.03),(hw+.003,y-s0*.14),(hw,y-s0*.34)];q_=np.array(p);d_=np.r_[0,np.cumsum(np.linalg.norm(np.diff(q_,axis=0),axis=1))];P=[np.array([np.interp(t,d_,q_[:,0]),np.interp(t,d_,q_[:,1])]) for t in np.linspace(0,d_[-1],44)]
    for _ in range(3): P=[P[0]]+[(P[i-1]+2*P[i]+P[i+1])/4 for i in range(1,len(P)-1)]+[P[-1]]
    k=s0;tag(sweep("Blade",[(x,q,z) for x,q in P],[(-.02*k,-h),(.006*k,-h),(.020*k,-h*.65),(.024*k,0),(.020*k,h*.65),(.006*k,h),(-.02*k,h)],e[mat],False,(0,0,1)),"Body")
    if over: [tag(box("Over",(.06,.05,h*2.5),e["rub"],(s*hw*.52,y+s0*(d+.02),z),(0,0,0),.016,3),"Body") for s in(-1,1)]
def tail(e,x,y,z,w=.10,h=.26):
    for s in(-1,1):
        tag(box("TailBox",(w+.02,.035,h+.02),e["rub"],(s*x,y+.004,z),(0,0,0),.01,3),"Body")
        for i,m in enumerate(("am","red","wh")): tag(box("Tail",(w,.024,h/3-.006),e[m],(s*x,y-.016,z+h/3*(1-i)),(0,0,0),.008,3),"Body")
def plank(e_,name,size,loc,rot=(0,0,0),b=.004): return tag(box(name,size,e_,loc,rot,b),"Body")
def pickup_detail(V,sp,e):
    yf,yr=sp["yf"],sp["yr"];B=lambda *a,**k:tag(box(*a,**k),"Body");wood=material("Wood","#6b5238","#a08a68",.85,0,.5,120,.75);tarp=material("Tarp","#6e6a4a","#8f8a66",.9,0,.35,160,.7);sack=material("Sack","#8f7c5a","#b3a27c",.95,0,.3,700,.7)
    B("GrilleBox",(1.10,.05,.20),e["dk"],(0,yf-.004,.70),b=.008);[B("Slat",(1.06,.014,.010),e["ch"],(0,yf+.022,.625+i*.030),b=.002) for i in range(6)];B("Centre",(.05,.018,.19),e["ch"],(0,yf+.026,.70),b=.004);front_lamps(V,sp,e,0,.70,.70,yf+.002,False);[B("Ind",(.17,.03,.045),e["am"],(s*.70,yf+.010,.585),b=.008,seg=3) for s in(-1,1)];bumper(e,.935,yf+.01,1,.47,.075,.07,"ch");bumper(e,.90,yr,-1,.50,.055,.05,"st",False)
    for s in(-1,1): tag(sweep("BonnetShut",[(s*.74,y,interp(y,sp["top"])+.006) for y in np.linspace(1.18,yf-.08,14)],rect(.006,.003,.2),e["dk"],False,(0,0,1)),"Body");tag(sweep("Crease",[(s*(.42-.03*t),1.2+(yf-.2-1.2)*t,interp(1.2+(yf-.2-1.2)*t,sp["top"])+.0195) for t in np.linspace(0,1,10)],[(-.018,-.002),(0,.006),(.018,-.002)],e["pa"],False,(0,0,1)),"Body");tag(sweep("Wiper",[(s*.40-.02,1.115,.945),(s*.40-.20,1.075,.975),(s*.40-.42,1.045,.995)],rect(.011,.009,.3),e["dk"],False,(0,0,1)),"Body")
    tail(e,.80,yr-.002,.74,.10,.24);B("Gate",(1.36,.012,.34),e["pa"],(0,yr-.006,.76),b=.012,seg=3);[B("GateRib",(1.20,.012,.05),e["pa"],(0,yr-.014,.68+i*.11),b=.014,seg=3) for i in range(2)];B("GateLatch",(.16,.03,.03),e["dk"],(0,yr-.022,.895),b=.006);B("PlateBack",(.50,.012,.16),e["dk"],(0,yr-.035,.50),b=.004)
    for i in range(8): plank(wood,"Plank",(.186,1.70,.022),(-.70+i*.2,-1.375,.755))
    for s in(-1,1):       # stake racks: posts, three boards, chain
        for y in(-.60,-1.08,-1.60,-2.14): B("Post",(.045,.045,.62),e["st"],(s*.835,y,1.24),b=.005)
        for i,z in enumerate((1.06,1.25,1.44)): plank(wood,"Rail",(.024,1.66,.115),(s*.805,-1.37,z),(0,0,.006*(i-1)))
        B("RackCap",(.05,1.68,.030),e["st"],(s*.835,-1.37,1.56),b=.006)
    B("Headache",(1.70,.045,.045),e["st"],(0,-.56,1.66),b=.008);[B("HBar",(.035,.035,.72),e["st"],(x,-.56,1.28),b=.006) for x in(-.60,-.2,.2,.60)]
    bm=bmesh.new();rng=np.random.RandomState(4);n,m=19,15;G=[[bm.verts.new((-.16+(i/(n-1)-.5)*1.16,-1.62+(j/(m-1)-.5)*1.02,.78+.46*(1-abs(i/(n-1)*2-1)**4)*(1-abs(j/(m-1)*2-1)**4)+.018*math.sin(i*1.3+j*.7)*math.sin(j*1.1)+.03*math.sin(i*.6))) for i in range(n)] for j in range(m)];[bm.faces.new((G[j][i],G[j][i+1],G[j+1][i+1],G[j+1][i])) for j in range(m-1) for i in range(n-1)];t=tag(obj("Tarp",bm,tarp),"Body");sub(t,1)
    for y in(-1.38,-1.86): tag(sweep("Rope",[(-.80,y,.95),(-.74,y,1.02),(-.45,y,1.235),(-.16,y,1.27),(.14,y,1.235),(.44,y,1.02),(.80,y,.95)],disc(.008,6),e["rub"],False,(0,1,0)),"Body")
    for k,(x,y,z) in enumerate(((.55,-.86,.84),(.18,-.84,.84),(.38,-.86,1.00))): o=box("Sack",(.34,.56,.17),sack,(x,y,z),(.03*k,0,.15*k),0);bevel(o,.06,5,60);tag(o,"Body")
    R=.31;tag(lathe("Spare",[(R*.60,-.07),(R*.72,-.085),(R*.94,-.078),(R,-.03),(R,.03),(R*.94,.078),(R*.72,.085),(R*.60,.07)],material("SpareTyre","#1b1b1c","#4a443c",.9,0,.4,300,.5),36,(.60,-1.78,.86),(.14,0,0)),"Body");tag(lathe("SpareRim",[(R*.60,.03),(R*.3,.02),(R*.28,.04),(0,.04)],e["st"],30,(.60,-1.78,.86),(.14,0,0)),"Body")
    cabin(V,sp,e,.90,.93,False)
def van_detail(V,sp,e):
    yf,yr=sp["yf"],sp["yr"];B=lambda *a,**k:tag(box(*a,**k),"Body");D=lambda *a,**k:tag(box(*a,**k),"RearDoor");wood=material("Wood","#5d4630","#8f7350",.8,0,.5,140,.75)
    B("GrilleBox",(1.05,.05,.30),e["dk"],(0,yf-.004,.76),b=.01);[B("Slat",(1.0,.016,.020),e["st"],(0,yf+.022,.645+i*.046),b=.004) for i in range(6)];front_lamps(V,sp,e,1,.70,.78,yf+.002,True);bumper(e,.985,yf+.01,1,.50,.095,.08,"st");B("Step",(1.60,.24,.035),e["st"],(0,yr-.13,.44),b=.006);[B("StepTread",(1.50,.012,.006),e["dk"],(0,yr-.05-.04*i,.460),b=0) for i in range(5)];[B("StepArm",(.05,.24,.06),e["st"],(s*.62,yr-.10,.40),b=.006) for s in(-1,1)];tail(e,.915,yr-.004,1.02,.085,.30)
    for s in(-1,1):
        for i in range(5): B("Rib",(.012,.05,1.02),e["pa"],(s*.972,-.55-i*.42,1.72),(0,s*-.035,0),b=.012,seg=3)
        B("Gutter",(.030,4.05,.022),e["st"],(s*.945,-.62,2.285),b=.005);B("SideRail",(.022,3.9,.05),e["rub"],(s*.995,-.3,.84),b=.008,seg=3);tag(sweep("Wiper",[(s*.42-.02,1.845,1.09),(s*.42-.20,1.80,1.15),(s*.42-.46,1.765,1.19)],rect(.012,.010,.3),e["dk"],False,(0,0,1)),"Body");B("FixVent",(.016,.40,.18),e["dk"],(s*.965,-1.3,2.08),(0,s*-.035,0),b=.006);[B("Louvre",(.018,.38,.012),e["pa"],(s*.972,-1.3,2.01+.028*i),(0,s*(.5),0),b=.002) for i in range(6)]
    B("BeaconBase",(1.16,.24,.045),e["st"],(0,1.02,2.475),b=.01);[tag(lathe("Beacon",[(.072,0),(.072,.07),(.060,.105),(0,.115)],e["red"] if s<0 else e["am"],28,(s*.36,1.02,2.49)),"Body") for s in(-1,1)];B("SirenHorn",(.20,.16,.09),e["ch"],(0,1.02,2.53),b=.03,seg=4);[B("RoofRib",(1.50,.06,.016),e["pa"],(0,.6-.55*i,2.455),b=.007,seg=3) for i in range(6)]
    B("CellFloor",(1.78,2.38,.03),e["st"],(0,-1.42,.50),b=0);[B("FloorRib",(.03,2.3,.008),e["st"],(-.75+.15*i,-1.42,.518),b=0) for i in range(11)]
    for s in(-1,1): plank(wood,"Bench",(.40,2.15,.045),(s*.69,-1.32,.80),b=.008);[B("BenchLeg",(.05,.05,.28),e["st"],(s*.62,-2.2+.88*i,.64),b=.004) for i in range(3)];B("Inner",(.02,2.35,1.50),e["st"],(s*.90,-1.40,1.55),b=0)
    B("Bulk",(1.80,.04,.78),e["st"],(0,-.20,.93),b=.004);[B("BulkBar",(.022,.022,1.0),e["st"],(-.84+.14*i,-.20,1.80),b=.003) for i in range(13)];[B("BulkRail",(1.80,.03,.03),e["st"],(0,-.20,z),b=.004) for z in(1.56,2.05)]
    # rear leaves. Window opening 1.10 x 0.46 around (0, -2.64, 1.87), bars kept clear of a face behind the glass
    y=-2.62;[B("Jamb",(.075,.11,1.62),e["pa"],(s*.915,y,1.52),b=.012,seg=3) for s in(-1,1)];B("Head",(1.90,.11,.09),e["pa"],(0,y,2.30),b=.012,seg=3)
    D("Low",(1.744,.050,.90),e["pa"],(0,y,1.186),b=.010,seg=3);D("Top",(1.744,.050,.145),e["pa"],(0,y,2.178),b=.010,seg=3);[D("Side",(.318,.050,.474),e["pa"],(s*.713,y,1.870),b=.006) for s in(-1,1)];D("Seam",(.006,.054,.88),e["dk"],(0,y,1.18),b=0)
    for s in(-1,1): D("Press",(.66,.012,.56),e["pa"],(s*.43,y-.028,1.17),b=.020,seg=4);D("PressIn",(.56,.010,.46),e["pa"],(s*.43,y-.034,1.17),b=.016,seg=4);[D("Hinge",(.10,.03,.055),e["st"],(s*.84,y-.032,z),b=.008,seg=3) for z in(.95,1.55,2.15)];tag(cyl("Pin",.012,.085,e["st"],(s*.895,y-.036,.95),n=12,b=.002),"RearDoor")
    tag(sweep("WinSeal",[(x,y-.030,z) for x,z in((-.55,1.64),(.55,1.64),(.55,2.10),(-.55,2.10))],rect(.030,.018,.4),e["rub"],True,(0,-1,0)),"RearDoor");[tag(cyl("Bar",.0125,.47,e["st"],(x,y-.050,1.87),n=12,b=0),"RearDoor") for x in(-.46,-.25,.25,.46)];[D("BarPlate",(1.14,.008,.030),e["st"],(0,y-.050,z),b=.002) for z in(1.625,2.115)]
    tag(cyl("LockBar",.011,1.40,e["st"],(.10,y-.050,1.42),n=12,b=.001),"RearDoor");D("LockHandle",(.20,.022,.035),e["st"],(.18,y-.062,1.34),b=.008,seg=3);D("Hasp",(.11,.018,.07),e["dk"],(.02,y-.048,1.34),b=.006);tag(lathe("Padlock",[(0,-.014),(.026,-.012),(.030,0),(.026,.012),(0,.014)],e["ch"],22,(.02,y-.070,1.275),(math.pi/2,0,0)),"RearDoor")
    cabin(V,sp,e,1.20,1.06,False)
def coach_detail(V,sp,e):
    yf,yr=sp["yf"],sp["yr"];B=lambda *a,**k:tag(box(*a,**k),"Body");bag=material("Luggage","#5b3427","#8b5f45",.8,0,.4,300,.7);tarp=material("Tarp","#7a6a45","#a08f62",.92,0,.3,160,.7)
    B("GrilleBox",(1.20,.05,.20),e["dk"],(0,yf-.004,.80),b=.01);[B("Slat",(1.16,.014,.011),e["ch"],(0,yf+.022,.725+i*.030),b=.002) for i in range(6)];front_lamps(V,sp,e,1,.82,.82,yf+.002,True);bumper(e,1.11,yf+.01,1,.56,.095,.08,"ch");bumper(e,1.11,yr-.01,-1,.56,.085,.07,"ch");tail(e,.97,yr-.004,1.00,.10,.34);B("PlateBack",(.50,.012,.16),e["dk"],(0,yr-.02,.80),b=.004)
    for s in(-1,1):
        B("BeltTrim",(.014,6.3,.022),e["ch"],(s*1.112,0,1.285),b=.004);B("LowTrim",(.016,2.4,.035),e["rub"],(s*1.118,.10,.80),b=.008,seg=3);tag(sweep("Wiper",[(s*.50-.02,yf+.01,1.36),(s*.50-.24,yf-.01,1.44),(s*.50-.56,yf-.03,1.50)],rect(.012,.010,.3),e["dk"],False,(0,0,1)),"Body")
        B("RackRail",(.030,3.7,.030),e["ch"],(s*.84,-.45,2.93),b=.008,seg=3);[tag(cyl("RackPost",.011,.20,e["ch"],(s*.84,y,2.83),n=10,b=0),"Body") for y in np.linspace(-2.2,1.3,6)];B("Ladder",(.022,.022,1.75),e["ch"],(s*.17-.52,yr-.075,1.95),b=.006)
    [B("Rung",(.34,.020,.020),e["ch"],(-.52,yr-.075,1.18+.26*i),b=.006) for i in range(7)];[B("RackBar",(1.70,.022,.018),e["ch"],(0,y,2.79),b=.004) for y in np.linspace(-2.2,1.3,8)]
    for (x,y,w,l,h,r,m) in((-.40,-1.5,.62,.44,.24,.1,bag),(.36,-1.3,.70,.48,.28,-.15,tarp),(-.25,-.72,.80,.50,.22,.05,tarp),(.45,-.55,.50,.62,.30,.2,bag),(-.38,.10,.58,.42,.26,-.08,bag),(-.36,-1.48,.50,.40,.20,.3,tarp)): o=box("Bag",(w,l,h),m,(x,y,2.80+h/2+(.24 if (x,y)==(-.36,-1.48) else 0)),(0,0,r),0);bevel(o,h*.28,5,60);tag(o,"Body");B("Strap",(.035,l+.01,h+.008),e["dk"],(x+w*.22,y,2.80+h/2+(.24 if (x,y)==(-.36,-1.48) else 0)),(0,0,r),b=.004)
    for i in range(5):
        y=-2.55+i*.95
        for s in(-1,1): seat(s*.56,y,.84,e["cl"],e["dk"],.86,.62,False);tag(sweep("Grab",[(s*.14,y-.33,1.10),(s*.14,y-.36,1.50),(s*.98,y-.36,1.50)],disc(.011,8),e["ch"],False,(0,1,0)),"Body")
    for s in(-1,1): B("HandRail",(.022,5.4,.022),e["ch"],(s*.34,-.2,2.52),b=.008,seg=3)
    V2=dict(V,seatz=.62);cabin(V2,sp,e,2.55,1.22,False,.98)
def piv(width,doors,z=.56,steer=(-.40,.53,.92),rear=None):
    p={"Steering":steer,"Wheel":(0,0,0)}
    for k,y in doors.items(): p["Door"+k+"L"]=(-width*.495,y,z);p["Door"+k+"R"]=(width*.495,y,z)
    if rear: p["RearDoor"]=rear
    return p
VEH={
"Sedan":dict(spec=SED,doors=SD,axles=(1.38,-1.34),track=.775,r=.32,paint=("#5f7c8c","#7d6a58"),cloth=("#4a4038","#6d6052"),detail=sedan_detail,pivots=piv(1.8,dict(F=.88,R=-.10))),
"Taxi":dict(spec=SED,doors=SD,axles=(1.38,-1.34),track=.775,r=.32,round=1,paint=("#0e1012","#4f4338"),paint2=("#d6cfbb","#8d7a5c"),zone=lambda c:c.z<.9 and (c.y>.898 or c.y<-1.005 or (c.y<-.80 and (c.y+1.34)**2+(c.z-.325)**2<.47**2)),wear=.3,cloth=("#5a2f24","#8a5a44"),detail=sedan_detail,pivots=piv(1.8,dict(F=.88,R=-.10))),
"Pickup":dict(spec=dict(yf=2.36,yr=-2.36,sill=.30,crease=.72,corner=.12,width=[(-2.36,.885),(-2.0,.895),(0,.905),(1.5,.905),(2.1,.885),(2.36,.865)],top=[(-2.36,.945),(1.12,.945),(1.6,.925),(2.15,.885),(2.36,.835)],
  cab=dict(belt=.92,roof=1.640,hw=.830,rhw=.690,yf=1.18,ryf=.74,yr=-.49,ryr=-.34,rf=.09,rr=.08,bow=.01,shield=[(-.715,.985),(.715,.985),(.615,1.570),(-.615,1.570)],rearglass=[(-.62,1.06),(.62,1.06),(.58,1.54),(-.58,1.54)])),
  doors={"F":dict(poly=[(.985,.345),(.985,.93),(.96,.965),(.690,1.585),(-.215,1.600),(-.215,.345)],hinge=.88,win=[(.865,1.000),(.640,1.530),(-.160,1.540),(-.160,1.000)])},cuts=lambda:[prism("Bed",[(-.60,.755),(-.60,3),(-2.30,3),(-2.30,.755)],"x",-.79,.79,.0)],
  axles=(1.52,-1.48),track=.80,r=.36,tw=.20,paint=("#c9c5b6","#8a6a50"),wear=.34,cloth=("#4b463c","#70695a"),detail=pickup_detail,pivots=piv(1.85,dict(F=.88,R=-.10)),bz=.47),
"Van":dict(spec=dict(yf=2.66,yr=-2.64,sill=.36,crease=.86,corner=.13,width=[(-2.64,.975),(0,.985),(1.7,.985),(2.3,.945),(2.66,.90)],top=[(-2.64,1.06),(1.86,1.06),(2.2,1.02),(2.5,.965),(2.66,.90)],
  cab=dict(belt=1.03,roof=2.395,hw=.960,rhw=.900,yf=1.93,ryf=1.44,yr=-2.655,ryr=-2.645,rf=.12,rr=.05,bow=.01,shield=[(-.83,1.12),(.83,1.12),(.765,2.06),(-.765,2.06)],sides=[[(1.56,1.13),(1.47,1.13),(1.47,1.62)]])),
  doors={"F":dict(poly=[(1.30,.62),(1.30,2.10),(.24,2.10),(.24,.42),(1.14,.42)],hinge=1.15,win=[(1.235,1.13),(1.235,1.98),(.305,1.98),(.305,1.13)])},cuts=lambda:[prism("RearHole",[(-.885,.725),(.885,.725),(.885,2.265),(-.885,2.265)],"y",-3,-2.35,.02)],
  axles=(1.72,-1.62),track=.865,r=.38,tw=.20,paint=("#1c2c44","#5f5648"),paint2=("#c8c3b2","#8d7c62"),zone=lambda c:.985<c.z<1.10 and c.y<1.80,wear=.26,strip=0,cloth=("#33363a","#52565b"),detail=van_detail,pivots=piv(2.0,dict(F=1.15),rear=(-.88,-2.62,1.62),steer=(-.40,.87,1.12)),seatz=.62,far=3000),
"Coach":dict(spec=dict(yf=3.36,yr=-3.34,sill=.42,crease=1.02,corner=.24,width=[(-3.34,1.10),(3.36,1.10)],top=[(-3.34,1.31),(3.2,1.31),(3.36,1.28)],crown=.0,nose=0.,
  cab=dict(belt=1.285,roof=2.660,hw=1.090,rhw=1.010,yf=3.352,ryf=3.12,yr=-3.332,ryr=-3.22,rf=.24,rr=.22,bow=.012,shield=[(-.90,1.40),(.90,1.40),(.86,2.36),(-.86,2.36)],rearglass=[(-.82,1.50),(.82,1.50),(.78,2.28),(-.78,2.28)],sides=[[(a,1.42),(a,2.28),(a-.92,2.28),(a-.92,1.42)] for a in(1.06,.04,-.98,-2.0)]+[[(2.92,1.42),(2.84,2.28),(2.36,2.28),(2.36,1.42)]])),
  doors={"F":dict(poly=[(2.20,.60),(2.20,2.40),(1.18,2.40),(1.18,.60)],hinge=2.15,win=[(2.13,1.42),(2.13,2.28),(1.25,2.28),(1.25,1.42)])},
  axles=(2.15,-1.95),track=.96,r=.42,tw=.23,paint=("#cfc4a4","#8a7558"),paint2=("#7c2f28","#9a6a50"),zone=lambda c:c.z<1.02 or (abs(c.y)>3.24 and c.z<1.31) or 2.44<c.z<2.60,wear=.28,strip=0,cloth=("#4a2a28","#7a4a40"),detail=coach_detail,pivots=piv(2.25,dict(F=2.15),steer=(-.40,2.14,1.24)),far=3200,bz=.56),
}
if __name__=="__main__":
    for n in (sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []) or list(VEH): build(n)
