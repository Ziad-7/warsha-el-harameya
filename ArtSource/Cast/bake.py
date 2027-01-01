"""Paints in texture space: for every texel of a UV layout, where on the model is it?"""
import numpy as np,moderngl
from scipy.ndimage import distance_transform_edt
_c=None
def ctx():
    """One GL context per process; a second one would make the first unusable."""
    global _c
    if _c is None: _c=moderngl.create_standalone_context()
    return _c
def maps(uv,tris,attrs,size,rank=None):
    """rank: where surfaces share a texel (inner lip, inside of a lid) the vertex with the larger rank wins.
    attrs: list of (n,3) arrays. Returns float images (size,size,3) per attribute, row 0 = v 0, and a coverage mask."""
    c=ctx();c.enable(moderngl.DEPTH_TEST);pr=c.program(vertex_shader="#version 330\nin vec2 u;in vec3 a;in float r;out vec3 v;void main(){v=a;gl_Position=vec4(u*2.-1.,r,1);}",fragment_shader="#version 330\nin vec3 v;out vec4 o;void main(){o=vec4(v,1);}");ib=c.buffer(tris.astype("i4").tobytes());out=[];rank=np.zeros(len(uv)) if rank is None else 1-2*(rank-rank.min())/max(np.ptp(rank),1e-9)*.99-.005
    for a in attrs:
        fb=c.framebuffer([c.renderbuffer((size,size),components=4,dtype="f4")],c.depth_renderbuffer((size,size)));fb.use();fb.clear(0,0,0,0,depth=1.);va=c.vertex_array(pr,[(c.buffer(np.hstack([uv,a,rank[:,None]]).astype("f4").tobytes()),"2f 3f 1f","u","a","r")],ib);va.render();d=np.frombuffer(fb.read(components=4,dtype="f4"),"f4").reshape(size,size,4);m=d[...,3]>.5;out.append(d[...,:3].astype(float));fb.release()
    return out,m
def pad(img,mask):
    """Spread colours past the island edges so mip maps do not pick up the background."""
    i=distance_transform_edt(~mask,return_distances=False,return_indices=True);return img[i[0],i[1]]
