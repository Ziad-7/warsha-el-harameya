"""Offline GPU preview (moderngl). Used only while authoring; the game never needs it."""
import numpy as np, moderngl
from PIL import Image
VS="""#version 330
in vec3 p;in vec3 n;in vec3 c;uniform mat4 m;out vec3 vn;out vec3 vc;out vec3 vp;
void main(){gl_Position=m*vec4(p,1);vn=n;vc=c;vp=p;}"""
FS="""#version 330
in vec3 vn;in vec3 vc;in vec3 vp;out vec4 o;uniform vec3 eye;
void main(){vec3 n=normalize(vn);vec3 v=normalize(eye-vp);if(dot(n,v)<0)n=-n;
vec3 k=normalize(vec3(-.5,.75,.6)),r=normalize(vec3(.8,.3,-.5));
vec3 l=vec3(1.,.93,.82)*max(dot(n,k),0)*.95+vec3(.45,.6,.9)*max(dot(n,r),0)*.45+mix(vec3(.16,.14,.13),vec3(.26,.3,.36),n.y*.5+.5);
vec3 c=vc*l;o=vec4(pow(c,vec3(1/2.2)),1);}"""
_ctx=None
def normals(v,t):
    n=np.zeros_like(v);a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]];f=np.cross(b-a,c-a)
    for i in range(3): np.add.at(n,t[:,i],f)
    return n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12)
def render(parts,yaw,center,height,size=(500,800),pitch=0.,dist=6.):
    """parts: list of (verts,tris,color rgb linear or per vertex, normals or None). yaw 0 looks at the face (+Z)."""
    global _ctx
    if _ctx is None: _ctx=moderngl.create_standalone_context()
    ctx=_ctx;w,h=size;prog=ctx.program(vertex_shader=VS,fragment_shader=FS)
    f=ctx.framebuffer([ctx.renderbuffer((w,h),samples=4)],ctx.depth_renderbuffer((w,h),samples=4));f.use();ctx.enable(moderngl.DEPTH_TEST);f.clear(.42,.45,.48,1)
    y,p=np.radians(yaw),np.radians(pitch);d=np.array([np.sin(y)*np.cos(p),np.sin(p),np.cos(y)*np.cos(p)])
    c=np.array(center,float);eye=c+d*dist;fw=-d
    r=np.cross([0,1,0],fw);r/=np.linalg.norm(r);u=np.cross(fw,r)   # left-handed like Unity
    V=np.eye(4);V[0,:3]=r;V[1,:3]=u;V[2,:3]=fw;V[:3,3]=-V[:3,:3]@eye
    F=dist/(height/2);n_,f_=.05,50;P=np.array([[F*h/w,0,0,0],[0,F,0,0],[0,0,(f_+n_)/(f_-n_),-2*f_*n_/(f_-n_)],[0,0,1,0]])
    prog["m"].write((P@V).T.astype("f4").tobytes());prog["eye"].value=tuple(eye)
    for v,t,col,nn in parts:
        if nn is None: nn=normals(v,t)
        col=np.broadcast_to(np.asarray(col,float)[...,:3],(len(v),3))
        vb=ctx.buffer(np.hstack([v,nn,col]).astype("f4").tobytes());ib=ctx.buffer(np.asarray(t,"i4").tobytes())
        va=ctx.vertex_array(prog,[(vb,"3f 3f 3f","p","n","c")],ib);va.render();va.release();vb.release();ib.release()
    o=ctx.simple_framebuffer((w,h));ctx.copy_framebuffer(o,f);im=Image.frombytes("RGB",(w,h),o.read()).transpose(Image.FLIP_TOP_BOTTOM);o.release();f.release();return im
def row(ims):
    W=sum(i.width for i in ims);s=Image.new("RGB",(W,max(i.height for i in ims)));x=0
    for i in ims: s.paste(i,(x,0));x+=i.width
    return s
def col(ims):
    s=Image.new("RGB",(max(i.width for i in ims),sum(i.height for i in ims)));y=0
    for i in ims: s.paste(i,(0,y));y+=i.height
    return s
