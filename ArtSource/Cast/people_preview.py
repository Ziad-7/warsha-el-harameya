"""Textured look at the written files, before Unity sees them.   python people_preview.py out.png name [name ...] [--face]"""
import sys,struct,os,numpy as np,moderngl,heads as H
from PIL import Image
Image.MAX_IMAGE_PIXELS=None
VS="#version 330\nin vec3 p;in vec3 n;in vec3 c;in vec3 t;in float k;uniform mat4 m;out vec3 vn,vc,vt,vp;flat out float vk;void main(){gl_Position=m*vec4(p,1);vn=n;vc=c;vt=t;vp=p;vk=k;}"
FS="""#version 330
in vec3 vn,vc,vt,vp;flat in float vk;out vec4 o;uniform vec3 eye;uniform sampler2DArray A,H,N;
void main(){vec3 n=normalize(vn);if(!gl_FrontFacing)discard;vec3 al=vc;float L=floor(vt.z+.5);
if(L>63.5){vec4 h=texture(H,vec3(vt.xy,L-64));if(h.a<.35)discard;al*=pow(h.rgb,vec3(2.2));}else if(L>.5){al*=pow(texture(A,vec3(vt.xy,L)).rgb,vec3(2.2));
 if(L<15.5){vec3 b=texture(N,vec3(vt.xy,L)).xyz*2-1;vec3 dx=dFdx(vp),dy=dFdy(vp);vec2 ux=dFdx(vt.xy),uy=dFdy(vt.xy);vec3 a=cross(dy,n),e=cross(n,dx);vec3 T=a*ux.x+e*uy.x,B=a*ux.y+e*uy.y;float q=inversesqrt(max(dot(T,T),dot(B,B))+1e-20);n=normalize(T*q*b.x+B*q*b.y+n*b.z);}}
vec3 v=normalize(eye-vp),kd=normalize(vec3(-.5,.75,.6)),r=normalize(vec3(.8,.3,-.5));vec3 l=vec3(1.,.93,.82)*max(dot(n,kd),0)*1.5+vec3(.45,.6,.9)*max(dot(n,r),0)*.5+mix(vec3(.20,.18,.17),vec3(.32,.36,.42),n.y*.5+.5);
float s=pow(max(dot(n,normalize(kd+v)),0),vk==6.?180.:24.)*(vk==6.?.9:.05);o=vec4(pow(al*l+s,vec3(1/2.2)),1);}"""
D=f"{H.ROOT}/Assets/CastUnit/Data";TEX=f"{H.ROOT}/Assets/CastUnit/Textures"
def body(n):
    d=open(f"{D}/Bodies/{n}.wsbd.bytes","rb").read();_,vc,ic,bc=struct.unpack_from("<4i",d,4);o=20;g={}
    for _ in range(bc): l=d[o];nm=d[o+1:o+1+l].decode();g[nm]=np.frombuffer(d,"<f4",3,o+1+l);o+=1+l+48
    s,hb=struct.unpack_from("<2f",d,o);o+=8+12*bc;a=np.frombuffer(d,"<f4",vc*18,o).reshape(vc,18);o+=vc*72+vc*20;return a[:,:3],a[:,3:6],a[:,6:9],a[:,15:18],a[:,10],np.frombuffer(d,"<i4",ic,o).reshape(-1,3),g,hb,s
def head(n,shape=None):
    p=next((f"{D}/{k}/{n}.wshd.bytes" for k in("People","Crowd") if os.path.exists(f"{D}/{k}/{n}.wshd.bytes")),None)
    if not p: return None
    d=open(p,"rb").read();v,vc,ic,bs,_=struct.unpack_from("<5i",d,4);a=np.frombuffer(d,"<f4",vc*15,72).reshape(vc,15).copy();t=np.frombuffer(d,"<i4",ic,72+vc*60).reshape(-1,3);o=72+vc*60+ic*4
    for _ in range(bs):
        l=d[o];nm=d[o+1:o+1+l].decode();o+=1+l;k,=struct.unpack_from("<i",d,o);o+=4;i=np.frombuffer(d,"<i4",k,o);o+=4*k;q=np.frombuffer(d,"<i2",k*3,o).reshape(-1,3)*1e-5;o+=6*k
        if shape and nm in shape: a[i,:3]+=q*shape[nm]
    return a[:,:3],a[:,3:6],a[:,6:9],a[:,10:13],a[:,13],t
def arr(c,path,g,rows,comp):
    im=np.asarray(Image.open(path).convert("RGB" if comp==3 else "RGBA"));z=im.shape[1]//g;n=g*rows;b=np.stack([im[(i//g)*z:(i//g+1)*z,(i%g)*z:(i%g+1)*z][::-1] for i in range(n)]);t=c.texture_array((z,z,n),comp,b.tobytes());t.build_mipmaps();t.filter=(moderngl.LINEAR_MIPMAP_LINEAR,moderngl.LINEAR);t.anisotropy=8;return t
def main(out,names,face):
    c=moderngl.create_standalone_context();pr=c.program(vertex_shader=VS,fragment_shader=FS);ta=arr(c,TEX+"/People_Colour.jpg",7,7,3);th=arr(c,TEX+"/People_Hair.png",4,3,4);tn=arr(c,TEX+"/People_Normal.jpg",4,4,3);ta.use(0);th.use(1);tn.use(2);pr["A"].value=0;pr["H"].value=1;pr["N"].value=2;c.enable(moderngl.DEPTH_TEST);ims=[]
    for n in names:
        b="Guard" if n.startswith("Guard") else n;V,N,C,U,K,T,G,hb,s=body(b);h=head(n,{"JawOpen":.5,"Smile":1.} if face=="talk" else None);P=[(V,N,C,U,K,T)]
        if h is not None: hv=h[0]+G["Head"]+[0,0,-hb];P.append((hv,)+h[1:])
        y=G["Head"][1]+.06
        for yaw,cen,ht in(((0,y,.34),(40,y,.34),(88,y,.34)) if face else ((0,.9*s,1.95),(40,.9*s,1.95),(180,.9*s,1.95))):
            w,hh=(420,420) if face else (300,620);f=c.framebuffer([c.renderbuffer((w,hh),samples=4)],c.depth_renderbuffer((w,hh),samples=4));f.use();f.clear(.44,.47,.50,1);a=np.radians(yaw);d=np.array([np.sin(a),.03,np.cos(a)]);ct=np.array([0,cen,0]);dist=5;e=ct+d*dist;fw=-d/np.linalg.norm(d);r=np.cross([0,1,0],fw);r/=np.linalg.norm(r);u=np.cross(fw,r);M=np.eye(4);M[0,:3]=r;M[1,:3]=u;M[2,:3]=fw;M[:3,3]=-M[:3,:3]@e;F=dist/(ht/2);Q=np.array([[F*hh/w,0,0,0],[0,F,0,0],[0,0,50.1/49.9,-5/49.9*2*.5],[0,0,1,0]]);pr["m"].write((Q@M).T.astype("f4").tobytes());pr["eye"].value=tuple(e);c.front_face="cw";c.enable(moderngl.CULL_FACE);c.disable(moderngl.CULL_FACE)
            for X in P: vb=c.buffer(np.hstack([X[0],X[1],X[2],X[3],X[4][:,None]]).astype("f4").tobytes());c.vertex_array(pr,[(vb,"3f 3f 3f 3f 1f","p","n","c","t","k")],c.buffer(X[5].astype("i4").tobytes())).render()
            o=c.simple_framebuffer((w,hh));c.copy_framebuffer(o,f);ims.append(Image.frombytes("RGB",(w,hh),o.read()).transpose(Image.FLIP_TOP_BOTTOM))
    k=6;w,hh=ims[0].size;s=Image.new("RGB",(w*k,hh*((len(ims)+k-1)//k)))
    for i,x in enumerate(ims): s.paste(x,(i%k*w,i//k*hh))
    s.save(out)
if __name__=="__main__": a=[x for x in sys.argv[1:] if x[:2]!="--"];main(a[0],a[1:],"talk" if "--talk" in sys.argv else "--face" in sys.argv)
