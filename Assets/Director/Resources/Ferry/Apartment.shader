Shader "Ferry/Apartment" {
 Properties { _Tint("Tint",Color)=(1,1,1,1) _Plate("Ink",2D)="white"{} _Kind("Finish",Float)=0 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Plate); SAMPLER(sampler_Plate);
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;float _Kind;
 CBUFFER_END
 float _Landing;
 struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
 V vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
 V o;o.w=TransformObjectToWorld(p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(n);o.uv=uv;return o;}
 float grain(float2 p){float3 a=frac(p.xyx*.1031);a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float3 spot(float3 p,float3 n,float3 light,float3 tint,float falloff){
 float3 v=light-p;return tint*(.17+.83*saturate(dot(n,normalize(v))))/(1+dot(v,v)*falloff);}
 float contact(float2 p,float2 center,float2 extent,float softness){
 float2 d=abs(p-center)-extent;
 return 1-smoothstep(0,softness,length(max(d,0)));
}
half4 frag(V i):SV_Target{
 float3 p=i.w,n=normalize(i.n),eye=normalize(_WorldSpaceCameraPos-p);
 float2 uv=i.uv;
 if(_Kind==3)uv=frac(p.xz/1.72);
 float3 c=SAMPLE_TEXTURE2D(_Plate,sampler_Plate,uv).rgb*_Tint.rgb;
 float2 q=p.xy+float2(.38,1)*p.z;
 float s=grain(floor(q*165)), fleck=grain(floor(q*18));
 if(_Kind==1)return half4(c*1.17,1);
 if(_Kind==7)return half4(c*(.92+.08*cos(uv.y*624)),1);
 if(_Kind==8)return half4(c*(.44+.62*saturate(dot(n,normalize(eye+float3(-.65,.9,0)))))+.017,1);
 if(_Kind==4)c*=.69+.16*fleck+.15*grain(floor(float2(p.x*7,p.z*330+sin(p.x*33)*2)))+step(.96,s)*.15;
 if(_Kind==5)c*=.8+.11*fleck+.09*grain(floor(q*5));
 float3 l=float3(.21,.24,.28)*(.75+.27*n.y);
 l+=spot(p,n,float3(-2.25,1.46,2.24),float3(4.8,2.49,.96),1.8);
 l+=spot(p,n,float3(1.36,2.06,3.41),float3(.58,1.15,1.68),.43);
 l+=spot(p,n,float3(2.33,1.1,1.48),float3(.41,.69,.77),1.34);
 l+=spot(p,n,float3(-1.7,1.94,-3.08),float3(2.1,1.47,.72)*_Landing,.96);
 l+=spot(p,n,float3(0,2.9,-.57),float3(1.18,.84,.5),.44);
 float ao=saturate((3.65-abs(p.x))*2)*saturate(abs(3.04-abs(p.z))*3)*saturate(abs(p.y)*5);
 // Contact under fixed furniture and weathered edges in the painted stair.
 if(n.y>.93 && abs(p.y)<.02){
    float shade=contact(p.xz,float2(-1.62,2.36),float2(1.36,.46),.48);
    shade=max(shade,contact(p.xz,float2(2.87,-.56),float2(.57,1.42),.38));
    shade=max(shade,contact(p.xz,float2(1.18,-.61),float2(.38,.62),.27));
    shade=max(shade,contact(p.xz,float2(2.87,2.21),float2(.65,.41),.44));
    shade=max(shade,contact(p.xz,float2(-3.12,-.68),float2(.35,1.12),.35));
    l*=1-.55*shade;
 }
 if(n.y>.91 && abs(p.y-.835)<.003){
    float shadow=contact(p.xz,float2(-2.63,2.06),float2(.30,.13),.17);
    shadow=max(shadow,contact(p.xz,float2(-2.31,2.54),float2(.11,.11),.15));
    shadow=max(shadow,contact(p.xz,float2(-.58,2.58),float2(.19,.12),.12));
    l*=1-.55*shadow;
 }
 if(_Kind==5 && abs(n.y)<.1){
    float age=grain(floor(q*5))*.12+grain(floor(q*31))*.1;
    float damp=1-smoothstep(.05,.48,p.y-age);
    c=lerp(c,c*float3(.52,.57,.46),damp*.62);
 }
 float3 rgb=c*l*(.79+.22*s)*(.70+.30*ao);
 rgb+=.024*pow(1-saturate(dot(eye,n)),4);
 return half4(lerp(rgb,float3(.105,.17,.23),saturate(length(_WorldSpaceCameraPos-i.w)*.024-.16)),1);
 }
 ENDHLSL
 }
 }
}
