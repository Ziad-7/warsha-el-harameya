Shader "Harameya/CastCharacterLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _DetailMap ("Fabric/Skin Detail Map", 2D) = "gray" {}
        _DetailStrength ("Detail Strength", Range(0, 1)) = 0.25
        _DetailTiling ("Detail Tiling", Float) = 4.0
        _UseVertexColor ("Use Vertex Color", Range(0, 1)) = 1.0
        _Smoothness ("Smoothness", Range(0, 1)) = 0.22
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _WrapDiffuse ("Skin Wrap Diffuse", Range(0, 0.5)) = 0.16
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.18
        _RimColor ("Rim Color", Color) = (0.55, 0.68, 0.85, 1)
        _AmbientBoost ("Cabin Ambient Floor", Range(0, 0.5)) = 0.08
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

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap);
            SAMPLER(sampler_DetailMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _RimColor;
                half _DetailStrength;
                float _DetailTiling;
                half _UseVertexColor;
                half _Smoothness;
                half _Metallic;
                half _WrapDiffuse;
                half _RimStrength;
                half _AmbientBoost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half4  color      : COLOR;
                float  fogFactor  : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half3 EvaluateLight(Light light, half3 normalWS, half3 viewDirWS, half3 albedo, half wrap, half smoothness, half metallic)
            {
                half3 lightDir = normalize(light.direction);
                half ndotlRaw = dot(normalWS, lightDir);
                half ndotl = saturate((ndotlRaw + wrap) / (1.0h + wrap));
                half atten = light.distanceAttenuation * light.shadowAttenuation;

                // Subtle Blinn-Phong specular for wet jacket, glasses, skin sheen
                half3 halfVec = normalize(lightDir + viewDirWS);
                half ndoth = saturate(dot(normalWS, halfVec));
                half specPower = lerp(8.0h, 96.0h, smoothness * smoothness);
                half specStrength = lerp(0.04h, 0.35h, smoothness) + metallic * 0.45h;
                half3 specColor = lerp(half3(1.0h, 1.0h, 1.0h), albedo, metallic);
                half3 spec = specColor * (pow(ndoth, specPower) * specStrength * saturate(ndotlRaw + 0.1h));

                return (albedo * (1.0h - metallic * 0.7h) * ndotl + spec) * light.color * atten;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 normalWS = normalize(input.normalWS);
                half3 viewDirWS = normalize(GetWorldSpaceViewDir(input.positionWS));

                half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half3 vertRgb = lerp(half3(1.0h, 1.0h, 1.0h), input.color.rgb, _UseVertexColor);
                half3 albedo = baseSample.rgb * vertRgb * _BaseColor.rgb;

                // Subtle fabric / skin grain detail modulation
                half detailVal = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, input.uv * _DetailTiling).g;
                albedo *= lerp(1.0h, 0.65h + detailVal * 0.7h, _DetailStrength);

                // Ambient SH + soft hemisphere floor so faces stay readable in dim 2006 cabin lighting
                half3 sh = SampleSH(normalWS);
                half hemi = normalWS.y * 0.5h + 0.5h;
                half3 cabinFloor = lerp(half3(0.16h, 0.14h, 0.13h), half3(0.24h, 0.28h, 0.34h), hemi) * _AmbientBoost;
                half3 color = albedo * (sh * 0.85h + cabinFloor);

                // Main directional light with shadows
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                color += EvaluateLight(mainLight, normalWS, viewDirWS, albedo, _WrapDiffuse, _Smoothness, _Metallic);

                // Additional lights (headlights, interior cabin fill, street lamps, green crossing signal)
                #if defined(_ADDITIONAL_LIGHTS)
                    uint pixelLightCount = GetAdditionalLightsCount();
                    for (uint li = 0u; li < pixelLightCount; ++li)
                    {
                        Light addLight = GetAdditionalLight(li, input.positionWS, half4(1, 1, 1, 1));
                        color += EvaluateLight(addLight, normalWS, viewDirWS, albedo, _WrapDiffuse, _Smoothness, _Metallic);
                    }
                #endif

                // Subtle cool predawn rain rim for clear character silhouettes in darkness
                half fresnel = pow(1.0h - saturate(dot(normalWS, viewDirWS)), 3.2h);
                color += _RimColor.rgb * fresnel * _RimStrength * (0.35h + 0.65h * hemi);

                // Passing street lamps warm the camera-facing side of the cabin.
                half closeLight = 1.0h - smoothstep(1.3h, 4.0h, distance(_WorldSpaceCameraPos,input.positionWS));
                half key = saturate(dot(normalWS,normalize(viewDirWS + float3(-.58,.46,-.32))));
                float travel = smoothstep(0.08,0.95,cos(input.positionWS.x * .52));
                color += closeLight * albedo * key * half3(.80h,.45h,.22h) * (.29h+.58h*travel);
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

