Shader "Ferry/Print" {
 Properties { _Tint ("Paint", Color) = (1,1,1,1) _Mode("Finish",Float)=0 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint; float _Mode;
 CBUFFER_END
 float4 _FerryLamp;
 struct V { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; };
 V vert(float4 p:POSITION,float3 n:NORMAL) {
 V o; o.w=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);return o;
 }
 float noise(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float4 frag(V i):SV_Target{
 float3 p=i.w,N=normalize(i.n),eye=_WorldSpaceCameraPos-p;
 float d=length(eye);
 float grit=noise(floor((p.xz+p.y*float2(.34,1))*125));
 float3 ray=_FerryLamp.xyz-p;
 float pool=1/(1+dot(ray,ray)*.22);
 float rim=pow(1-saturate(dot(N,normalize(eye))),4);
 float3 paint=_Tint.rgb;
 if(_Mode==0 && p.y>.15)paint*=.95+.05*noise(floor((p.xz+p.y)*42));
 float3 sun=float3(.68,.78,1.0)*(.106+.58*saturate(dot(N,normalize(float3(.35,1,-.46)))));
 float3 lamp=float3(1,.49,.18)*(pool*2.9*saturate(dot(N,normalize(ray)))+.21*saturate(dot(N,normalize(float3(-1,.3,.23)))));
 float3 light=paint*(sun+lamp+_FerryLamp.w*.35)*(.85+.27*grit)+rim*float3(.029,.05,.06);
 if (_Mode==1)light=paint*1.75;
 if (_Mode==2) {
 float r=noise(floor(p.xz*float2(3,80)+grit*.8));
 float shine=pow(saturate(1-abs(N.y*normalize(eye).y)),5);
 light+=float3(.045,.085,.12)*shine*(.25+r*.8);
 float2 q=p.xz;
 float2 diff=q-_FerryLamp.xz;
 light+=float3(1,.33,.055)*.64/(1+pow(abs(diff.x)+.15*r,2)*3+diff.y*diff.y*.12)*r;
 if(_FerryLamp.w<0.01){
 float2 a=abs(float2(abs(q.x-2.14+(q.y-4.5)*.05)-.65,q.y-3.2));
 light+=float3(.01,1,.47)*r*.45/(1+35*pow(abs(q.x-4.72)+r*.2,2)+.55*(q.y-6)*(q.y-6));
 light+=float3(1,.034,.005)*r/(1+50*a.x*a.x+a.y*a.y*1.8);
 }
 }
 if (_Mode==3)light=lerp(paint*.12,float3(.1,.2,.22),rim)+float3(.35,.18,.08)*pool;
 return float4(lerp(light,float3(.021,.058,.079)+_FerryLamp.w*float3(.18,.1,.06),1-exp(-max(0,d-4)*.021)),1);
 }
 ENDHLSL
 }
 }
}
