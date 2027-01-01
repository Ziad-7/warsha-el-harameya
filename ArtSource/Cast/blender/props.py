"""Three close-up props, modelled in Blender.   blender -b -P blender/props.py -- [Watch Bag Cuffs]
Writes the editable .blend next to this file, and the FBX plus baked maps into Assets/CastUnit/Props."""
import sys,os,math,bpy,bmesh;HERE=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,HERE)
from kit import *
OUT=os.path.normpath(HERE+"/../../../Assets/CastUnit/Props");PIC=os.environ.get("CAST_PICTURES",HERE+"/pictures");os.makedirs(OUT,exist_ok=True);os.makedirs(PIC,exist_ok=True)
TAU=2*math.pi
def watch():
    """2006 quartz on a leather strap. Forearm runs along Z, the dial faces +X... worn size: oval wrist 45 x 57 mm."""
    steel=material("Steel","#8d9094","#d9dadb",.30,.9,.5,2500,.55,.16);dark=material("Dial","#15181d","#22262c",.45,.1,.1,1800,.3);lume=material("Index","#cfc9b0","#e6e0c8",.4,0,.1,500,.2);lea=material("Strap","#35200f","#7a5033",.55,0,.28,1500,.7,.42);thr=material("Thread","#b59a6c","#c9b083",.8,0,.2,900,.5);glass=material("Crystal","#10141a","#10141a",.05,0,0,200,0);gold=material("Crown","#a07a34","#d6b468",.3,.9,.6,1500,.5)
    a,b=.0226,.0284;X=a+.0040;rx=(0,math.pi/2,0)          # dial axis = X
    lathe("Case",[(.0,-.0042),(.0172,-.0042),(.0186,-.0034),(.0196,-.0010),(.0196,.0014),(.0188,.0028),(.0176,.0036),(.0170,.0036),(.0168,.0028),(.0160,.0026),(.0,.0026)],steel,64,(X,0,0),rx)
    lathe("Bezel",[(.0166,.0026),(.0168,.0042),(.0176,.0047),(.0186,.0042),(.0190,.0030)],steel,64,(X,0,0),rx)
    for i in range(60): an=TAU*i/60;box("Notch",(.0005,.0007,.0011),dark,(X+.00455,.0179*math.cos(an),.0179*math.sin(an)),(an,0,0),0)
    cyl("Dial",.0164,.0004,dark,(X+.0028,0,0),rx,48,0);lathe("Chapter",[(.0150,.0031),(.0164,.0034)],steel,48,(X,0,0),rx)
    for i in range(12): an=TAU*i/12;l=.0036 if i%3==0 else .0022;box("Index",(.0005,.0011 if i%3==0 else .0007,l),lume,(X+.0032,.0128*math.sin(an),.0128*math.cos(an)),(-an,0,0),.0001,1)
    for l,w,an,x in((.0078,.0013,.95,.0036),(.0118,.0009,2.35,.0040),(.0126,.0004,4.1,.0044)): box("Hand",(.0003,w,l),lume if w>.0005 else gold,(X+x,l*.42*math.sin(an),l*.42*math.cos(an)),(-an,0,0),0)
    cyl("Pin",.0010,.0016,gold,(X+.0042,0,0),rx,16,.0002);box("Date",(.0003,.0030,.0022),lume,(X+.0031,.0085,0),(0,0,0),.0001,1)
    lathe("Crystal",[(.0165,.0036),(.0150,.0046),(.0100,.0052),(.0,.0054)],glass,48,(X,0,0),rx)if False else None
    cyl("Crown",.0029,.0036,gold,(X+.0002,.0214,0),(math.pi/2,0,0),20,.0003);[box("Knurl",(.0006,.0030,.0006),gold,(X+.0002+.0029*math.cos(t),.0214,.0029*math.sin(t)),(0,-t,0),0) for t in(TAU*i/14 for i in range(14))]
    for sy in(-1,1):
        for sz in(-1,1): box("Lug",(.0046,.0072,.0032),steel,(X-.0032,sy*.0192,sz*.0092),(0,0,-sy*.62),.0008,3)
        cyl("Bar",.0007,.0172,steel,(X-.0052,sy*.0206,0),(0,0,0),10,0)
    # strap follows the wrist; 2.3 mm leather, padded at the case, tail laid over the far side
    def wrist(t,o): return Vector(((a+o)*math.cos(t),(b+o)*math.sin(t),0))
    def strap(nm,t0,t1,o0,o1,w0,w1,n=30):
        bm=bmesh.new();R=[]
        for i in range(n+1):
            u=i/n;t=t0+(t1-t0)*u;o=o1+(o0-o1)*max(0,1-u*4.5)**1.4;w=w0+(w1-w0)*u;th=.0023+.0013*max(0,1-u*4);p=wrist(t,o);d=Vector((math.cos(t)/(a+o),math.sin(t)/(b+o),0)).normalized();R.append([bm.verts.new(p+d*y+Vector((0,0,x))) for x,y in((-w/2,0),(-w/2,th*.72),(-w/2+.0012,th),(0,th*1.10),(w/2-.0012,th),(w/2,th*.72),(w/2,0))])
        for p,q in zip(R,R[1:]):
            for j in range(7): bm.faces.new((p[j],p[(j+1)%7],q[(j+1)%7],q[j]))
        bm.faces.new(R[0][::-1]);bm.faces.new(R[-1]);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);return obj(nm,bm,lea)
    strap("StrapA",.70,math.pi+.30,.0062,.0010,.0180,.0150);strap("StrapB",-.70,-math.pi+.02,.0062,.0006,.0180,.0150);strap("Tail",math.pi+.18,math.pi+1.02,.0012,.0030,.0150,.0142,14)
    for s0,t0,t1,o0,o1 in((1,.80,math.pi+.1,.0046,.0010),(-1,-.80,-math.pi+.2,.0046,.0006)):
        for sz in(-1,1):
            bm=bmesh.new()
            for i in range(34):
                u=(i+.5)/34;t=t0+(t1-t0)*u;o=o1+(o0-o1)*max(0,1-u*4.5)**1.4+.0023+.0013*max(0,1-(u+.04)*4);w=.0180-.003*u;d=Vector((math.cos(t)/(a+o),math.sin(t)/(b+o),0)).normalized();tg=Vector((-d.y,d.x,0));p=wrist(t,o)+Vector((0,0,sz*(w/2-.0019)))+d*.00005;ring=[[bm.verts.new(p+tg*q*.00095+(d*math.sin(x)+Vector((0,0,1))*math.cos(x))*.00028*k) for x in(0,math.pi/2,math.pi,math.pi*1.5)] for q,k in((-1,.5),(0,1),(1,.5))]
                for g,h in zip(ring,ring[1:]): [bm.faces.new((g[j],g[(j+1)%4],h[(j+1)%4],h[j])) for j in range(4)]
            bmesh.ops.recalc_face_normals(bm,faces=bm.faces);obj("Stitch",bm,thr)
    t=math.pi+.12;c=wrist(t,.0040);tg=Vector((-math.sin(t),math.cos(t),0));pts=[c+tg*y+Vector((0,0,z)) for y,z in((-.0058,-.0098),(.0058,-.0098),(.0058,.0098),(-.0058,.0098))];sweep("Buckle",pts,rect(.0017,.0014),steel,True,(math.cos(t),math.sin(t),0));sweep("Tongue",[c+tg*-.0055,c+tg*.0068],rect(.0012,.0009),steel,False,(math.cos(t),math.sin(t),0))
    for q in(.52,.86): t=math.pi+q;c=wrist(t,.0030);n_=Vector((math.cos(t),math.sin(t),0));sweep("Keeper",[c+n_*y+Vector((0,0,z)) for y,z in((-.0035,-.0086),(.0022,-.0086),(.0022,.0086),(-.0035,.0086))],rect(.0012,.0042),lea,True,Vector((-math.sin(t),math.cos(t),0)))
    for i in range(4): t=math.pi+.28+i*.16;n_=Vector((math.cos(t),math.sin(t),0));cyl("Hole",.00085,.0006,dark,wrist(t,.0052-.0002*i),(0,math.pi/2,t),10,0)
def cuffs():
    """Hinge-less chain handcuffs, one pair, closed on a 56 x 46 mm wrist. Each bracelet lies in XY; +X is the thumb side."""
    st=material("Nickel","#7e8288","#dcdde0",.34,.95,.75,2200,.65,.18);dk=material("Keyway","#0c0d0f","#1b1c1e",.6,.4,.1,900,.3);ru=material("Rivet","#a4a7ab","#e2e3e5",.28,.95,.6,1500,.55)
    def bracelet(x0):
        g=lambda r,t,z=0:Vector((x0+r*.0300*math.cos(t),r*.0255*math.sin(t),z))
        for z in(-.0041,.0041):       # cheek plates
            sweep("Cheek",[g(1.07,math.radians(d),z) for d in range(-118,64,7)],rect(.0078,.0019,.3),st,False,(0,0,1))
        arc=[g(1.06,math.radians(d)) for d in range(48,262,6)];sweep("Arm",arc,rect(.0066,.0042,.28),st,False,(0,0,1))
        for i in range(17): t=math.radians(196+i*4);p=g(1.19,t);box("Tooth",(.0015,.0016,.0036),st,p,(0,0,t+.35),.0002,1)
        box("Lock",(.0165,.0240,.0112),st,g(1.17,math.radians(-62)),(0,0,math.radians(-62)+math.pi/2*0+.0),.0016,3)
        L=g(1.17,math.radians(-62));cyl("Key",.0021,.0114,dk,L+Vector((.002,-.002,0)),(0,0,0),16,0);cyl("Post",.0008,.0118,st,L+Vector((.002,-.002,0)),(0,0,0),10,0);box("Slot",(.0046,.0012,.0114),dk,L+Vector((-.0035,.004,0)),(0,0,.6),0)
        for d in(56,-20,-100): cyl("Rivet",.0029,.0112,ru,g(1.07,math.radians(d)),(0,0,0),18,.0005)
        return g(1.30,math.radians(-62))
    a=bracelet(-.060)
    for o in list(bpy.data.objects): o["half"]=1
    b=bracelet(.060)
    # swivels and two welded links between the lock boxes
    n=7;P=[a.lerp(b,(i+.5)/n)+Vector((0,-.006-.010*math.sin(math.pi*(i+.5)/n),0)) for i in range(n)]
    for e in(a,b): cyl("Swivel",.0036,.0060,ru,e+Vector((0,-.001,0)),(math.pi/2,0,0),16,.0006)
    for i,p in enumerate(P):
        u=(b-a).normalized();v=Vector((0,0,1)) if i%2 else Vector((0,1,0));sweep("Link",[p+u*(.0105*math.cos(t))*(1 if abs(math.cos(t))>.0 else 1)+v*(.0052*math.sin(t)) for t in(TAU*k/20 for k in range(20))],disc(.00165,8),st,True,(u.cross(v))).name=f"Link{i}"
def bag():
    """Worn satchel, 30 x 23 x 8 cm, two buckled straps. Hangs at the hip; -Y is the outside. The long shoulder strap is cloth-side geometry."""
    lea=material("Leather","#40230f","#94623a",.52,0,.42,420,.75,.36);edge=material("Edge","#26140a","#5f3c22",.6,0,.40,700,.6);thr=material("Thread","#c0a471","#d6bf90",.85,0,.2,900,.5);br=material("Brass","#8a6a32","#dcc07a",.32,.9,.8,1500,.6,.2);lin_=material("Lining","#3b3a35","#55534b",.9,0,.2,1500,.5)
    W,H,D=.300,.225,.080
    def shell(nm,hw,hh,y,bulge,n=17,m=13,mat=lea,th=.0028,sag=.0):
        bm=bmesh.new();V=[]
        for j in range(m):
            v=j/(m-1)*2-1
            for i in range(n):
                u=i/(n-1)*2-1;k=(1-abs(u)**3.2)*(1-abs(v)**3.2);cr=max(0,abs(u)+abs(v)-1.62)/.38;x=u*hw*(1-.05*cr);z=v*hh*(1-.05*cr)-sag*(1-u*u)*(v>0)*v;V.append(bm.verts.new((x,y-bulge*k+.0016*math.sin(u*7+v*3),z)))
        for j in range(m-1):
            for i in range(n-1): q=j*n+i;bm.faces.new((V[q],V[q+1],V[q+n+1],V[q+n]))
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces);o=obj(nm,bm,mat);solid(o,th,0);bevel(o,.0008,2,50);return o
    shell("Front",W/2,H/2,-D/2,.014);shell("Back",W/2,H/2,D/2,-.005)
    rim=[];r=.030
    for cx,cz,a0 in((W/2-r,-H/2+r,-90),(W/2-r,H/2,0)): pass
    path=[Vector((-W/2,0,H/2-.004))]+[Vector((-W/2+r-r*math.cos(t),0,-H/2+r-r*math.sin(t))) for t in(math.pi/2*k/6 for k in range(7))]+[Vector((W/2-r+r*math.sin(t),0,-H/2+r-r*math.cos(t))) for t in(math.pi/2*k/6 for k in range(7))]+[Vector((W/2,0,H/2-.004))]
    sweep("Gusset",path,[(-D/2,-.0013),(-D*.2,-.0055),(0,-.0085),(D*.2,-.0055),(D/2,-.0013),(D/2,.0013),(D*.2,-.0027),(0,-.0057),(-D*.2,-.0027),(-D/2,.0013)],lea,False,lambda i:(Vector((0,0,0))-path[i]).normalized()*1.0 if i not in(0,len(path)-1) else Vector((1 if i==0 else -1,0,0)))
    for y in(-D/2-.0015,D/2+.0015): sweep("Piping",[p+Vector((0,y,0)) for p in path],disc(.0026,8),edge,False,(0,1,0))
    box("Mouth",(W-.012,D-.010,.004),lin_,(0,0,H/2-.014),(0,0,0),.001)
    # flap: from the back edge, over the top, down two thirds of the front, with a soft roll and turned corners
    prof=[(D/2+.004,H/2-.050),(D/2+.0055,H/2-.012),(D/2-.002,H/2+.006),(0,H/2+.0125),(-D/2+.004,H/2+.009),(-D/2-.0115,H/2-.006),(-D/2-.0175,H/2-.040),(-D/2-.0205,H/2-.085),(-D/2-.0200,H/2-.125),(-D/2-.0178,H/2-.150)];bm=bmesh.new();n=19;R=[]
    for j,(y,z) in enumerate(prof):
        row=[]
        for i in range(n): u=i/(n-1)*2-1;e=max(0,(j-7)/2);hw=W/2+.005-.018*e*max(0,abs(u)-.0)**6;row.append(bm.verts.new((u*hw,y+.006*abs(u)**4*(j>4)+.0012*math.sin(u*9+j),z+(.020*abs(u)**5*(j>=8)) -.0025*math.cos(u*2.5)*(j in(2,3,4)))))
        R.append(row)
    for p,q in zip(R,R[1:]): [bm.faces.new((p[i],p[i+1],q[i+1],q[i])) for i in range(n-1)]
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces);f=obj("Flap",bm,lea);sub(f,1);solid(f,.0030,0);bevel(f,.0009,2,45)
    fl=lambda u,j:Vector((u*(W/2-.004),prof[j][0]-.0022,prof[j][1]+(.020*abs(u)**5*(j>=8))+.006));stitches("FlapStitch",[fl(-.97,5),fl(-.97,6),fl(-.97,7),fl(-.96,8)]+[fl(u/10,9) for u in range(-9,10)]+[fl(.96,8),fl(.97,7),fl(.97,6),fl(.97,5)],thr,.0052,.0034,.0005,(0,-1,0))
    stitches("FrontStitch",[Vector((p.x*.955,-D/2-.0022,p.z*.955)) for p in path],thr,.0052,.0034,.0005,(0,-1,0));stitches("BackStitch",[Vector((p.x*.955,D/2+.0022,p.z*.955)) for p in path],thr,.0052,.0034,.0005,(0,1,0))
    for s in(-1,1):
        x=s*.078;P=[Vector((x,y-.0032 if z<H/2 else y,z+(.0032 if z>=H/2 else 0))) for y,z in prof[3:]]+[Vector((x,-D/2-.0200,-H/2+.060)),Vector((x,-D/2-.0178,-H/2+.046))];sweep("Strap",P,rect(.0230,.0026,.3),edge,False,lambda i,P=P:Vector((0,-1,.0)) if i>1 else Vector((0,0,1)))
        for q in(-1,1): stitches("StrapStitch",[p+Vector((q*.0090,-.0014 if i>1 else 0,.0014 if i<=1 else 0)) for i,p in enumerate(P)][1:-1],thr,.0048,.0030,.0004,(0,-1,0))
        c=Vector((x,-D/2-.0222,-H/2+.072));sweep("Buckle",[c+Vector((a,0,b)) for a,b in((-.0160,-.0125),(.0160,-.0125),(.0160,.0125),(-.0160,.0125))],disc(.0017,8),br,True,(0,-1,0));sweep("Prong",[c+Vector((0,-.0015,.0125)),c+Vector((0,-.0030,0)),c+Vector((0,-.0012,-.0135))],disc(.0011,6),br,False,(1,0,0));box("Loop",(.0270,.0046,.0085),edge,c+Vector((0,.0006,.026)),(0,0,0),.0009)
        for i in range(3): cyl("Hole",.0016,.0008,lin_,(x,-D/2-.0214-.0004*i,-H/2+.060-.0*i+.022*0-.0075*i+.0035),(math.pi/2,0,0),10,0)
        # D-ring and tab for the shoulder strap
        box("Tab",(.0060,.0260,.0420),edge,(s*(W/2+.0070),0,H/2-.030),(0,0,0),.0012);sweep("Ring",[Vector((s*(W/2+.0078),y,H/2-.004+z)) for y,z in((-.0150,0),(.0150,0),(.0150,.008),(.0095,.0165),(-.0095,.0165),(-.0150,.008))],disc(.0016,8),br,True,(1,0,0));cyl("TabRivet",.0036,.0084,br,(s*(W/2+.0070),0,H/2-.042),(0,math.pi/2,0),16,.0007)
    bevel(box("Handle",(.110,.0200,.0034),edge,(0,.004,H/2+.0260),(0,0,0),.0009),.0009);[box("Foot",(.014,.018,.016),edge,(s*.052,.004,H/2+.0190),(0,0,0),.0012) for s in(-1,1)]
if __name__=="__main__":
    a=sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
    for nm,fn,view in(("Watch",watch,(1.3,-.55,.75)),("Cuffs",cuffs,(.15,-.75,1.)),("Bag",bag,(.55,-1.35,.50))):
        if a and nm not in a: continue
        reset();fn();parts=[o.name for o in bpy.data.objects];bpy.ops.wm.save_as_mainfile(filepath=f"{HERE}/{nm}.blend",compress=True)      # editable, with live modifiers
        for q in bpy.data.objects:       # remember which vertices belong to one bracelet and one link, for the two game pieces
            if q.get("half"): q.vertex_groups.new(name="bracelet").add(range(len(q.data.vertices)),1,"REPLACE")
            if q.name=="Link1": q.vertex_groups.new(name="link").add(range(len(q.data.vertices)),1,"REPLACE")
        o=finish(nm,OUT)
        for g in("bracelet","link") if nm=="Cuffs" else ():
            c=o.copy();c.data=o.data.copy();bpy.context.collection.objects.link(c);gi=c.vertex_groups[g].index;bm=bmesh.new();bm.from_mesh(c.data);dl=bm.verts.layers.deform.active;bmesh.ops.delete(bm,geom=[v for v in bm.verts if gi not in v[dl]],context="VERTS");co=[v.co for v in bm.verts];m=Vector([(min(q[k] for q in co)+max(q[k] for q in co))/2 for k in range(3)]) if g=="link" else Vector((-.060,0,0));[setattr(v,"co",v.co-m) for v in bm.verts];bm.to_mesh(c.data);bm.free();c.name=c.data.name="Cuff_"+g.capitalize()
            if g=="link":    # lay the link along +Y (Unity +Z) with its flat side up
                from mathutils import Matrix as Mx;pts=np.array([v.co for v in c.data.vertices]);_,_,vt=np.linalg.svd(pts-pts.mean(0),full_matrices=False);R=Mx((tuple(vt[1]),tuple(vt[0]),tuple(np.cross(vt[1],vt[0]))));c.data.transform(R.to_4x4())
            export(c,f"{OUT}/Prop_{c.name}.fbx");bpy.data.objects.remove(c)
        if nm=="Cuffs": o.vertex_groups.clear()
        export(o,f"{OUT}/Prop_{nm}.fbx");picture(o,f"{PIC}/{nm}_paint.png",view=view,tex=(f"{OUT}/Prop_{nm}_Base.png",f"{OUT}/Prop_{nm}_Surface.png"));picture(o,f"{PIC}/{nm}_wire.png",view=view,wire=True);print("PROP",nm,"parts",len(parts),flush=True)
