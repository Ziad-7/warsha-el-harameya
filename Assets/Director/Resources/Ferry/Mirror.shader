Shader "Ferry/RearView" {
 Properties { _Image ("Image", 2D) = "black" {} }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass { Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Image); SAMPLER(sampler_Image);
 struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(float4 p:POSITION,float2 uv:TEXCOORD0){V o;o.pos=TransformObjectToHClip(p.xyz);o.uv=uv;return o;}
 float4 frag(V i):SV_Target{
 float2 q=(i.uv-.5)*float2(3,1);
 float2 d=abs(q)-float2(1.38,.38);
 float edge=length(max(d,0))+min(0,max(d.x,d.y));
 clip(.12-edge);
 float3 silver=SAMPLE_TEXTURE2D(_Image,sampler_Image,float2(1-i.uv.x,i.uv.y)).rgb;
 silver=silver*float3(.81,.98,1)+float3(.01,.02,.032)+.027*smoothstep(.52,.6,i.uv.x+i.uv.y*.19);
 return float4(lerp(silver,float3(.009,.011,.014),smoothstep(.055,.066,edge)),1);
 }
 ENDHLSL
 }
 }
}
