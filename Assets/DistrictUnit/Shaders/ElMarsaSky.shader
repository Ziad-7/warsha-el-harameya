Shader "Harameya/ElMarsaSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.075, 0.11, 0.16, 1)
        _HorizonColor ("Horizon Color", Color) = (0.21, 0.27, 0.34, 1)
        _GroundColor ("Ground Bounce", Color) = (0.08, 0.095, 0.115, 1)
        _DawnColor ("Eastern Dawn Blush", Color) = (0.58, 0.36, 0.30, 1)
        _DawnProgress ("Dawn Progress", Range(0, 1)) = 0.22
        _CloudDensity ("Cloud Density", Range(0, 1)) = 0.72
        _CloudSpeed ("Cloud Speed", Range(0, 0.2)) = 0.015
        _SunDir ("Dawn Sun Direction", Vector) = (0.94, 0.12, 0.30, 0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _DawnColor;
                half _DawnProgress;
                half _CloudDensity;
                half _CloudSpeed;
                float4 _SunDir;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * vnoise(p);
                    p = p * 2.03 + float2(13.7, 7.1);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = d.y;
                float upMask = saturate(h);
                float downMask = saturate(-h * 3.0);

                // Base overcast predawn gradient (brightened for moody readable cinematic silhouettes)
                half3 sky = lerp(_HorizonColor.rgb * 1.45, _ZenithColor.rgb * 1.55, pow(upMask, 0.56));
                sky = lerp(sky, _GroundColor.rgb * 1.25, downMask);

                // Subtle eastern dawn glow above the Nile ferry
                float3 sd = normalize(_SunDir.xyz);
                float eastAlign = saturate(dot(normalize(float3(d.x, max(d.y, -0.05), d.z)), sd));
                float horizonBand = exp(-abs(h - 0.08) * 4.4);
                half dawnStrength = (0.48 + 0.55 * _DawnProgress);
                sky += _DawnColor.rgb * pow(eastAlign, 2.2) * horizonBand * dawnStrength * 1.35;
                sky += half3(0.98, 0.74, 0.52) * pow(eastAlign, 12.0) * exp(-abs(h - 0.05) * 7.0) * dawnStrength * 0.75;

                // Drifting low December overcast cloud deck
                if (h > 0.01)
                {
                    float2 uv = d.xz / (h + 0.22) * 1.45;
                    float t = _Time.y * _CloudSpeed;
                    float c1 = fbm(uv + float2(t, t * 0.4));
                    float c2 = fbm(uv * 2.1 - float2(t * 0.65, -t * 0.3));
                    float cloud = saturate((c1 * 0.65 + c2 * 0.35 - (1.0 - _CloudDensity) * 0.52) * 1.85);
                    float edgeFade = smoothstep(0.01, 0.20, h);
                    half3 cloudDark = lerp(_ZenithColor.rgb * 1.15, _HorizonColor.rgb * 1.15, pow(1.0 - upMask, 1.4));
                    half3 cloudLit = lerp(cloudDark, _DawnColor.rgb * 1.18 + half3(0.28, 0.24, 0.24), pow(eastAlign, 2.0) * (1.0 - cloud * 0.42) * dawnStrength);
                    sky = lerp(sky, lerp(cloudLit, cloudDark, cloud * 0.48), cloud * edgeFade * 0.80);
                }

                // Subtle low mist at horizon
                float mist = exp(-abs(h) * 11.0);
                sky = lerp(sky, lerp(_HorizonColor.rgb * 1.35, _DawnColor.rgb * 0.90, pow(eastAlign, 1.8) * dawnStrength * 0.58), mist * 0.62);

                return half4(max(sky, 0.0), 1.0);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
