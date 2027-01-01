Shader "Ferry/Glass" {
 Properties { _Tint ("Tint", Color)=(1,1,1,1) _Mode("Finish",Float)=0 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent+100" "RenderType"="Transparent"}
 Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;float _Mode;
 CBUFFER_END
 struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0) {
 V o; o.uv=uv; o.pos=TransformObjectToHClip(p.xyz); if(_Mode>0)o.pos=float4(uv*2-1,0,1);return o;}
 float rnd(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float4 frag(V i):SV_Target{
 if(_Mode<0){
 // A diegetic window under the rain layer. Keep the center clear for the face.
 float2 q=abs(i.uv-.5);
 float edge=smoothstep(.29,.5,max(q.x,q.y));
 float streak=exp(-80*abs(i.uv.x+i.uv.y*.28-.39));
 return float4(_Tint.rgb,_Tint.a*(.22+.53*edge+.25*streak));
 }
 if(_Mode==0){
 float2 q=i.uv-.5;float r=length(q)*2;
 return float4(_Tint.rgb,saturate((exp(-5*r)+exp(-55*abs(q.y)-6*abs(q.x))*.26)*(1-r))*_Tint.a);
 }
 float2 uv=i.uv;
 float grain=rnd(i.pos.xy+frac(_Time.y)*17);
 float2 grid=uv*float2(58,31);
 grid.x+=uv.y*4;
 grid.y+=_Time.y*(.34+2*rnd(floor(grid.x).xx));
 float h=rnd(floor(grid));
 float2 p=frac(grid)-float2(.18+h*.66,.22+h*.56);
 float drop=length(p*float2(1,1.25));
 float glint=step(.86,h)*(1-smoothstep(.01,.14,drop))*smoothstep(-.08,.05,p.y);
 float2 q=uv*float2(128,7);q.x+=uv.y*17;q.y+=_Time.y*6.8;
 float streak=step(.85,rnd(floor(q)))*pow(saturate(1-abs(frac(q.x)-.5)*2),10)*smoothstep(.48,0.,abs(frac(q.y)-.5));
 float blink=.8+.2*sin(_Time.y*2);
 float3 c=float3(.32,.5,.51)+float3(.01,1,.44)*blink*exp(-length(uv-float2(.75,.65))*9);
 float rim=pow(length((uv-.5)*float2(1.38,1.36)),3);
 float a=(glint*.92+streak*.25+grain*.022)*_Tint.a;
 c=lerp(c,float3(.003,.009,.014),saturate(rim*.43/(.01+a+rim*.42)));
 a+=rim*.48;
 return float4(c,saturate(a));
 }
 ENDHLSL
 }
 }
}
