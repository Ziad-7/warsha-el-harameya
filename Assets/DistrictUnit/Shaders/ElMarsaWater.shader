Shader "Harameya/ElMarsaWater"
{
    Properties
    {
        _DeepColor ("Deep River Color", Color) = (0.045, 0.075, 0.095, 1)
        _ShallowColor ("Shore/Silt Color", Color) = (0.09, 0.125, 0.135, 1)
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.24, 0.31, 0.39, 1)
        _DawnReflectColor ("Dawn Reflection Tint", Color) = (0.72, 0.46, 0.35, 1)
        _FoamColor ("Foam Color", Color) = (0.62, 0.66, 0.68, 1)
        _RippleScale ("Ripple Scale", Float) = 0.22
        _FlowSpeed ("River Flow Speed", Float) = 0.35
        _WakeAmount ("Ferry Wake Amount", Range(0, 1)) = 0.25
        _FerryPos ("Ferry Center WS", Vector) = (214, 0, 72, 0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _SkyReflectColor;
                half4 _DawnReflectColor;
                half4 _FoamColor;
                float _RippleScale;
                float _FlowSpeed;
                half _WakeAmount;
                float4 _FerryPos;
            CBUFFER_END

            float waveHeight(float2 p, float t)
            {
                float w = 0.0;
                w += sin(p.x * 1.1 + t * 1.7 + sin(p.y * 0.7)) * 0.35;
                w += sin(p.y * 1.6 - t * 2.1 + p.x * 0.4) * 0.25;
                w += sin((p.x + p.y) * 2.7 + t * 2.8) * 0.14;
                w += sin((p.x * 3.8 - p.y * 2.9) - t * 3.4) * 0.09;
                return w;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz * _RippleScale;
                float t = _Time.y * _FlowSpeed;
                float e = 0.08;
                float h0 = waveHeight(p + float2(0, -t), t);
                float hx = waveHeight(p + float2(e, -t), t);
                float hz = waveHeight(p + float2(0, e - t), t);
                float3 n = normalize(float3((h0 - hx) * 0.95, 1.0, (h0 - hz) * 0.95));

                float3 viewDir = normalize(GetCameraPositionWS() - i.positionWS);
                float ndotv = saturate(dot(n, viewDir));
                float fresnel = pow(1.0 - ndotv, 3.2);

                // Quay wall proximity (x ~ 192 west bank, x ~ 290 east bank)
                float distWest = abs(i.positionWS.x - 192.0);
                float shoreMask = saturate(1.0 - distWest / 8.0);
                half3 baseCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, shoreMask);

                // Reflections of sky, eastern dawn, and main directional light
                float3 refl = reflect(-viewDir, n);
                float eastGlow = saturate(refl.x * 0.65 + 0.15);
                half3 envRefl = lerp(_SkyReflectColor.rgb * 0.85, _DawnReflectColor.rgb * 0.80, pow(eastGlow, 2.8) * 0.42);

                Light mainLight = GetMainLight();
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(n, halfVec)), 96.0);
                half3 amberGlint = half3(1.0, 0.72, 0.38) * pow(saturate(sin(i.positionWS.z * 0.25 + n.x * 6.0) * 0.5 + 0.5), 14.0) * shoreMask * 0.28;

                half3 col = lerp(baseCol, envRefl, saturate(fresnel * 0.85 + 0.12));
                col += mainLight.color * spec * 1.15 + amberGlint;

                // Subtle shore slap foam + ferry wake churn
                float shoreFoam = smoothstep(0.55, 0.92, shoreMask + h0 * 0.28) * 0.45;
                float2 dFerry = i.positionWS.xz - _FerryPos.xz;
                float ferryDist = length(dFerry * float2(0.75, 0.55));
                float wakeRing = exp(-abs(ferryDist - 9.5) * 0.55) * (0.5 + 0.5 * sin(ferryDist * 3.0 - _Time.y * 5.0));
                float wakeTrail = smoothstep(14.0, 0.0, abs(dFerry.y)) * smoothstep(0.0, 26.0, -dFerry.x) * exp(dFerry.x * 0.06);
                float foam = saturate(shoreFoam + (wakeRing * 0.45 + wakeTrail * 0.75) * _WakeAmount);

                col = lerp(col, _FoamColor.rgb, foam * 0.65);
                col = MixFog(col, i.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
