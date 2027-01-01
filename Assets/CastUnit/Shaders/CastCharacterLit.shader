Shader "Harameya/CastCharacterLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _DetailMap ("Fabric/Skin Detail Map", 2D) = "gray" {}
        _DetailStrength ("Detail Strength", Range(0, 1)) = 0.25
        _DetailTiling ("Detail Tiling", Float) = 4.0
        _BumpMap ("Cloth/Skin Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 0.55
        _BumpTiling ("Normal Tiling", Float) = 4.0
        _SmoothnessMap ("Smoothness Mask", 2D) = "white" {}
        _UseVertexColor ("Use Vertex Color", Range(0, 1)) = 1.0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.18
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _RainWetness ("Rain Shoulder Wetness", Range(0, 1)) = 0.18
        _WrapDiffuse ("Skin Wrap Diffuse", Range(0, 0.5)) = 0.16
        _EarTransmission ("Thin Ear Transmission", Range(0, 1)) = 0.35
        _TransmissionColor ("Ear Transmission Tint", Color) = (0.85, 0.28, 0.16, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.14
        _RimColor ("Rim Color", Color) = (0.50, 0.62, 0.78, 1)
        _AmbientBoost ("Cabin Ambient Floor", Range(0, 0.5)) = 0.09
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap);      SAMPLER(sampler_DetailMap);
            TEXTURE2D(_BumpMap);        SAMPLER(sampler_BumpMap);
            TEXTURE2D(_SmoothnessMap);  SAMPLER(sampler_SmoothnessMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _RimColor;
                half4 _TransmissionColor;
                half _DetailStrength;
                float _DetailTiling;
                half _BumpScale;
                float _BumpTiling;
                half _UseVertexColor;
                half _Smoothness;
                half _Metallic;
                half _RainWetness;
                half _WrapDiffuse;
                half _EarTransmission;
                half _RimStrength;
                half _AmbientBoost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 tangentWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                half4  color      : COLOR;
                float  fogFactor  : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                o.tangentWS = float4(normInputs.tangentWS, input.tangentOS.w);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half3 EvaluateLight(
                Light light, half3 normalWS, half3 viewDirWS, half3 albedo,
                half wrap, half smoothness, half metallic, half earMask)
            {
                half3 lightDir = normalize(light.direction);
                half ndotlRaw = dot(normalWS, lightDir);
                // Restrained wrapped diffuse with soft warm terminator shift for skin (avoids waxy look!)
                half ndotl = saturate((ndotlRaw + wrap) / (1.0h + wrap));
                half atten = light.distanceAttenuation * light.shadowAttenuation;

                // Subtle, physically grounded Blinn-Phong specular (matte cloth stays matte; damp shoulders catch rain)
                half3 halfVec = normalize(lightDir + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfVec));
                half specPower = lerp(10.0h, 92.0h, smoothness * smoothness);
                half specStrength = lerp(0.025h, 0.24h, smoothness) + metallic * 0.42h;
                half3 specColor = lerp(half3(1.0h, 1.0h, 1.0h), albedo, metallic);
                half3 spec = specColor * (pow(ndoth, specPower) * specStrength * saturate(ndotlRaw + 0.08h));

                // Cheap thin-ear back-light transmission strictly driven by real scene lights & vertex ear mask!
                half backLit = pow(saturate(dot(-lightDir, viewDirWS)), 2.5h) * (1.0h - saturate(ndotlRaw));
                half3 trans = _TransmissionColor.rgb * (backLit * earMask * _EarTransmission) * light.distanceAttenuation;

                return ((albedo * (1.0h - metallic * 0.68h) * ndotl + spec) * atten + trans) * light.color;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 geomNormal = normalize(input.normalWS);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Perturb normal via tangent-space cloth/skin normal map when valid tangent is present
                half3 normalWS = geomNormal;
                if (_BumpScale > 0.001h && dot(input.tangentWS.xyz, input.tangentWS.xyz) > 0.01h)
                {
                    half3 tangent = normalize(input.tangentWS.xyz);
                    half3 bitangent = normalize(cross(geomNormal, tangent) * (input.tangentWS.w < 0.0h ? -1.0h : 1.0h));
                    half3 nTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv * _BumpTiling), _BumpScale);
                    normalWS = normalize(tangent * nTS.x + bitangent * nTS.y + geomNormal * nTS.z);
                }

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 vertRgb = lerp(half3(1.0h, 1.0h, 1.0h), input.color.rgb, _UseVertexColor);
                half3 albedo = baseSample.rgb * vertRgb * _BaseColor.rgb;

                // Subtle fabric / skin weave detail modulation (preserves crisp face contrast)
                half detailVal = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, input.uv * _DetailTiling).g;
                albedo *= lerp(1.0h, 0.70h + detailVal * 0.60h, _DetailStrength);

                // Smoothness mask + subtle rain-dampened top-facing shoulder read (never sweating cloth!)
                half maskSm = SAMPLE_TEXTURE2D(_SmoothnessMap, sampler_SmoothnessMap, input.uv * _DetailTiling).r;
                half topRain = smoothstep(0.45h, 0.92h, geomNormal.y) * _RainWetness;
                half effSmoothness = saturate(_Smoothness * maskSm + topRain * 0.32h);
                albedo *= (1.0h - topRain * 0.14h); // Wet fabric darkens slightly

                // Ear transmission mask packed in vertex color alpha (0 on faces/clothes, 1 on thin outer ears)
                half earMask = saturate(input.color.a) * step(0.05h, _EarTransmission) * step(0.05h, _WrapDiffuse);

                // Ambient SH + soft directional cabin floor honoring actual scene lighting (no camera-glued light!)
                half3 sh = SampleSH(normalWS);
                half hemi = normalWS.y * 0.5h + 0.5h;
                half3 cabinFloor = lerp(half3(0.14h, 0.13h, 0.12h), half3(0.22h, 0.27h, 0.34h), hemi) * _AmbientBoost;
                half3 color = albedo * (sh * 0.88h + cabinFloor);

                // Real Main Light with shadows
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                color += EvaluateLight(mainLight, normalWS, viewDirWS, albedo, _WrapDiffuse, effSmoothness, _Metallic, earMask);

                // Real Additional Lights (cabin practicals, headlights, street lamps, green crossing signal)
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < pixelLightCount; ++li)
                    {
                        Light addLight = GetAdditionalLight(li, input.positionWS, half4(1, 1, 1, 1));
                        color += EvaluateLight(addLight, normalWS, viewDirWS, albedo, _WrapDiffuse, effSmoothness, _Metallic, earMask);
                    }
                #endif

                // Restrained cool predawn sky rim on upper silhouette edges only
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), 3.8h);
                color += _RimColor.rgb * fresnel * _RimStrength * (0.25h + 0.75h * hemi);

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
