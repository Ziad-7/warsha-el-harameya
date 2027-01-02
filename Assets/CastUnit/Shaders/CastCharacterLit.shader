Shader "Harameya/CastCharacterLit"
{
    // Painted 2006 look, one shader for scanned heads, tailored clothes, hands and small props.
    // Tailored meshes: COLOR = painted albedo + ambient occlusion, UV1 = (cloth type, roughness), UV2 = position at the cut.
    // People (UV0.z > 0): UV0 = picture and layer; 1-15 garments with folds, up to 63 skin and faces, from 64 hair cut out by alpha.
    // Heads and props:  COLOR = albedo + thin-ear mask (0..1, above 1.2 = wet eye), UV0 = optional face map.
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _DetailMap ("Fabric/Skin Detail Map", 2D) = "gray" {}
        _DetailStrength ("Detail Strength", Range(0, 1)) = 0.25
        _DetailTiling ("Detail Tiling", Float) = 4.0
        [Normal] _BumpMap ("Cloth/Skin Normal Map", 2D) = "bump" {}
        [Normal] _DenimMap ("Denim Normal Map", 2D) = "bump" {}
        _WeaveCotton ("Cotton weave, 32 mm tile", 2D) = "gray" {}
        _WeaveDenim ("Denim twill, 40 mm tile", 2D) = "gray" {}
        _WeaveKnit ("Knit, 60 mm tile", 2D) = "gray" {}
        _WeaveLeather ("Leather grain, 90 mm tile", 2D) = "gray" {}
        _PeopleMap ("People: skin, faces, garments", 2DArray) = "white" {}
        _PeopleHair ("People: hair, brows, lashes (alpha)", 2DArray) = "white" {}
        _PeopleBump ("People: folds of the garments", 2DArray) = "bump" {}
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
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.10
        _RimColor ("Rim Color", Color) = (0.50, 0.62, 0.78, 1)
        _AmbientBoost ("Cabin Ambient Floor", Range(0, 0.5)) = 0.09
        [Toggle(_TAILORED)] _Tailored ("Tailored mesh data", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        // Every pass shares this block, which keeps the SRP Batcher on for crowds.
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _RimColor, _TransmissionColor;
            half _DetailStrength, _BumpScale, _UseVertexColor, _Smoothness, _Metallic, _RainWetness, _WrapDiffuse, _EarTransmission, _RimStrength, _AmbientBoost, _Tailored;
            float _DetailTiling, _BumpTiling;
        CBUFFER_END
        // Depth and shadow passes drop the gaps between strands too. The layer is flat across a triangle, so a plain round is enough.
        #if _TAILORED
        #define CUT_HAIR(u) if (round(u.z) > 63.5) clip(SAMPLE_TEXTURE2D_ARRAY(_PeopleHair, sampler_PeopleHair, u.xy, round(u.z) - 64).a - 0.40);
        #else
        #define CUT_HAIR(u)
        #endif
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _TAILORED
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);       SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DetailMap);     SAMPLER(sampler_DetailMap);
            TEXTURE2D(_BumpMap);       SAMPLER(sampler_BumpMap);
            TEXTURE2D(_DenimMap);
            TEXTURE2D(_WeaveCotton);   SAMPLER(sampler_WeaveCotton);
            TEXTURE2D(_WeaveDenim); TEXTURE2D(_WeaveKnit); TEXTURE2D(_WeaveLeather);
            TEXTURE2D_ARRAY(_PeopleMap); SAMPLER(sampler_PeopleMap); TEXTURE2D_ARRAY(_PeopleHair); TEXTURE2D_ARRAY(_PeopleBump);
            TEXTURE2D(_SmoothnessMap); SAMPLER(sampler_SmoothnessMap);

            struct Attributes
            {
                float4 positionOS : POSITION; float3 normalOS : NORMAL; float3 uv : TEXCOORD0; float4 color : COLOR;
                #if _TAILORED
                float2 cloth : TEXCOORD1; float3 cut : TEXCOORD2;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half4 color : COLOR; float fog : TEXCOORD3;
                #if _TAILORED
                nointerpolation half2 kind : TEXCOORD4; half rough : TEXCOORD5; float3 cut : TEXCOORD6; float2 sheet : TEXCOORD7;
                #endif
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv.xy, _BaseMap); o.color = v.color; o.fog = ComputeFogFactor(o.positionCS.z);
                #if _TAILORED
                o.kind = half2(v.cloth.x, v.uv.z); o.rough = v.cloth.y; o.cut = v.cut; o.sheet = v.uv.xy;
                #endif
                return o;
            }

            struct Skin { half3 albedo, n, v, strand; half wrap, smooth, metal, ear, skin, eye, hair, satin; };

            half3 Shade(Light l, Skin s)
            {
                half3 d = normalize(l.direction); half raw = dot(s.n, d);
                half nl = saturate((raw + s.wrap) / (1.0h + s.wrap));
                // Painted value grouping: light side and shadow side read as two clear masses with a soft edge.
                nl = lerp(nl, smoothstep(0.0h, 0.82h, nl), 0.45h);
                // Skin keeps a warm edge where light turns to shadow.
                half edge = saturate(1.0h - abs(raw) * 3.2h) * s.skin;
                half3 diffuse = nl * lerp(half3(1, 1, 1), half3(1.16h, 0.94h, 0.86h), edge);
                half atten = l.distanceAttenuation * l.shadowAttenuation;
                half3 h = normalize(d + s.v); half p = exp2(2.0h + 8.0h * s.smooth);
                half f = 0.04h + 0.96h * pow(1.0h - saturate(dot(h, s.v)), 5.0h);
                half spec = pow(saturate(dot(s.n, h)), p) * (p + 8.0h) * 0.04h * saturate(raw * 4.0h);
                half3 tint = lerp(half3(f, f, f) * 1.5h, s.albedo * 2.2h, s.metal);
                tint = lerp(tint, s.albedo * 1.3h + 0.03h, s.satin);
                // Dry skin: a broad weak sheen and a small tighter one over the pores, never a single wet lobe.
                half3 gloss = tint * min(spec, 6.0h) * lerp(1.0h, 0.42h, s.skin * (1.0h - s.eye));
                if (s.hair > 0.5h)
                {
                    half th = dot(s.strand, h), sn = sqrt(saturate(1.0h - th * th)), lit = saturate(raw * 1.6h + 0.45h);
                    gloss = (pow(sn, 110.0h) * 0.022h + s.albedo * pow(sn, 26.0h) * 0.60h) * lit;
                }
                half back = pow(saturate(dot(-d, s.v)), 2.5h) * (1.0h - saturate(raw));
                return ((s.albedo * (1.0h - s.metal * 0.7h) * diffuse + gloss) * atten + _TransmissionColor.rgb * (back * s.ear * _EarTransmission * l.distanceAttenuation)) * l.color;
            }

            // Normal detail without stored tangents: the frame comes from screen derivatives of the projected cloth coordinate.
            half3 Relief(half3 n, float3 p, float2 ux, float2 uy, half3 t)
            {
                float3 dx = ddx(p), dy = ddy(p);
                float3 a = cross(dy, n), b = cross(n, dx);
                float3 T = a * ux.x + b * uy.x, B = a * ux.y + b * uy.y;
                float k = rsqrt(max(max(dot(T, T), dot(B, B)), 1e-12));
                return normalize(T * (k * t.x) + B * (k * t.y) + n * t.z);
            }

            half4 frag(Varyings i, FRONT_FACE_TYPE front : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Skin s; half3 g = normalize(i.normalWS); s.v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half occlusion = 1.0h; s.metal = _Metallic;
                #if _TAILORED
                    // 0 cotton, 1 denim, 2 leather, 3 knit, 4 nylon, 5 skin, 6 rubber, 7 metal, 8 hair, 9 satin
                    half layer = round(i.kind.y); float2 sx = ddx(i.sheet), sy = ddy(i.sheet);
                    [branch] if (layer > 63.5h) { half4 h = SAMPLE_TEXTURE2D_ARRAY_GRAD(_PeopleHair, sampler_PeopleMap, i.sheet, layer - 64.0h, sx, sy); clip(h.a - 0.40h); i.color.rgb *= h.rgb; }
                    else if (layer > 0.5h)
                    {
                        i.color.rgb *= SAMPLE_TEXTURE2D_ARRAY_GRAD(_PeopleMap, sampler_PeopleMap, i.sheet, layer, sx, sy).rgb;
                        if (layer < 15.5h) { half3 fold = SAMPLE_TEXTURE2D_ARRAY_GRAD(_PeopleBump, sampler_PeopleMap, i.sheet, layer, sx, sy).xyz * 2.0h - 1.0h; fold.xy *= 1.15h; g = Relief(g, i.positionWS, sx, sy, fold); }
                    }
                    half k = round(i.kind.x); half leather = k == 2, knit = k == 3, nylon = k == 4, skin = k == 5;
                    s.skin = skin; s.ear = 0.0h; s.eye = 0.0h; s.hair = k == 8; s.satin = k == 9; s.eye = k == 6 && layer == 16.0h && i.rough < 0.1h; s.metal = k == 7 ? 0.8h : 0.0h; occlusion = i.color.a;
                    // Weave is laid on the cloth as it was cut, along whichever side the panel faces. Explicit gradients hide the change of side.
                    float3 cx = ddx(i.cut), cy = ddy(i.cut); float3 face = abs(cross(cx, cy));
                    float2 uv, gx, gy;
                    if (face.z >= face.x && face.z >= face.y) { uv = i.cut.xy; gx = cx.xy; gy = cy.xy; }
                    else if (face.x >= face.y) { uv = i.cut.zy; gx = cx.zy; gy = cy.zy; }
                    else { uv = i.cut.xz; gx = cx.xz; gy = cy.xz; }
                    half near = saturate(1.5h - length(GetWorldSpaceViewDir(i.positionWS)) * 0.22h);
                    half weave = SAMPLE_TEXTURE2D_GRAD(_DetailMap, sampler_DetailMap, uv * 4.8, gx * 4.8, gy * 4.8).g;
                    half3 albedo; half cavity = 0.5h; s.n = g; s.strand = half3(0, 1, 0);
                    [branch] if (s.hair > 0.5h)
                    {
                        // cut = (across the lock 0..1, metres along it, lock number): long thin streaks and a tangent for the highlight
                        float2 st = float2(i.cut.x * 0.42 + i.cut.z * 7.0, i.cut.y * 1.3 + i.cut.z * 3.0);
                        half streak = layer > 63.5h ? 0.5h : SAMPLE_TEXTURE2D_GRAD(_DetailMap, sampler_DetailMap, st, float2(cx.x * 0.42, cx.y * 1.3), float2(cy.x * 0.42, cy.y * 1.3)).g;
                        // Hair falls: the strand direction is "down" laid on the surface. Smooth across locks, so the highlight is one band.
                        half3 fall = half3(0, 1, 0) - g * g.y; fall += half3(0.12h, 0, 0.2h) * (1.0h - saturate(length(fall) * 1.6h));
                        s.strand = normalize(fall + g * (streak - 0.5h) * 0.45h);
                        albedo = i.color.rgb * (0.40h + 1.20h * streak); s.smooth = 0.3h; s.wrap = 0.30h; occlusion = lerp(1.0h, occlusion, 0.85h);
                    }
                    else
                    {
                        float tile = k == 1 ? 25.0 : knit ? 16.667 : leather ? 11.111 : 31.25;
                        half amount = _BumpScale * (k == 1 ? 1.25h : knit ? 1.15h : leather ? 1.5h : nylon ? 0.35h : k == 0 ? 1.0h : 0.0h) * near;
                        half4 w = half4(0.5h, 0.5h, 0.5h, 0.5h);
                        if (amount > 0.01h)
                        {
                            float2 q = uv * tile, qx = gx * tile, qy = gy * tile;
                            w = k == 1 ? SAMPLE_TEXTURE2D_GRAD(_WeaveDenim, sampler_WeaveCotton, q, qx, qy) : knit ? SAMPLE_TEXTURE2D_GRAD(_WeaveKnit, sampler_WeaveCotton, q, qx, qy) :
                                leather ? SAMPLE_TEXTURE2D_GRAD(_WeaveLeather, sampler_WeaveCotton, q, qx, qy) : SAMPLE_TEXTURE2D_GRAD(_WeaveCotton, sampler_WeaveCotton, q, qx, qy);
                            cavity = w.a;
                        }
                        // Skin and crumpled cloth share one broad map; the thread-scale relief is added on top of it.
                        half broad = _BumpScale * (skin ? 0.10h : k >= 6 ? 0.0h : leather ? 0.35h : knit ? 0.25h : 0.30h);
                        float bt = skin ? 9.0 : 4.0;
                        half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BumpMap, uv * bt, gx * bt, gy * bt), broad);
                        t.xy += (w.xy * 2.0h - 1.0h) * amount;
                        s.n = Relief(g, i.positionWS, gx, gy, t);
                        albedo = i.color.rgb * lerp(1.0h, 0.72h + weave * 0.56h, _DetailStrength * (skin ? 0.3h : k >= 6 ? 0.2h : 1.0h));
                        albedo *= lerp(1.0h, 0.62h + 0.76h * cavity, near * (k <= 3 ? 0.75h : 0.0h));
                        // Worn twill shows its pale weft where the indigo has rubbed off.
                        if (k == 1) albedo = lerp(albedo, albedo * 1.35h + 0.012h, saturate(w.b * 1.8h - 0.9h) * near);
                        s.smooth = skin ? 0.30h + 0.10h * weave : (1.0h - i.rough) * (leather ? 0.55h + 0.65h * cavity : 1.0h) * (leather ? 0.8h + 0.4h * weave : 1.0h);
                        s.wrap = skin ? 0.24h : knit ? 0.22h : k == 0 ? 0.12h : 0.06h;
                    }
                    half rain = smoothstep(0.45h, 0.92h, g.y) * _RainWetness * (1.0h - skin) * occlusion;
                    albedo *= 1.0h - rain * 0.9h; s.smooth = saturate(s.smooth + rain * (nylon || leather ? 1.6h : 0.7h));
                    // Loose fibres catch light at the silhouette of knit and cotton; leather, nylon and satin stay clean.
                    half fuzz = (knit ? 0.55h : k == 0 ? 0.22h : 0.0h) * pow(1.0h - saturate(dot(g, s.v)), 3.0h); albedo *= 1.0h + fuzz;
                #else
                    s.skin = step(0.15h, _WrapDiffuse); s.wrap = _WrapDiffuse; s.hair = 0.0h; s.satin = 0.0h; s.strand = half3(0, 1, 0);
                    s.eye = step(1.2h, i.color.a) * s.skin;
                    half3 t = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv * _BumpTiling), _BumpScale);
                    s.n = _BumpScale > 0.001h && dot(i.uv, i.uv) > 1e-6 ? Relief(g, i.positionWS, ddx(i.uv), ddy(i.uv), t) : g;
                    half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * lerp(half3(1, 1, 1), i.color.rgb, _UseVertexColor);
                    half pore = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, i.uv * _DetailTiling).g;
                    albedo *= lerp(1.0h, 0.70h + pore * 0.60h, _DetailStrength);
                    // Hair and beard are dark in the painted albedo: keep them matte so they never read as plastic.
                    half dark = smoothstep(0.10h, 0.02h, dot(albedo, half3(0.3h, 0.6h, 0.1h))) * s.skin;
                    s.smooth = lerp(_Smoothness, 0.30h + 0.10h * pore, s.skin) * lerp(1.0h, 0.45h, dark); s.wrap *= 1.0h - dark * 0.6h;
                    // Eyes: smooth cornea, no wrap, unpainted highlight that follows the real lights.
                    s.smooth = lerp(s.smooth, 0.90h, s.eye); s.n = normalize(lerp(s.n, g, s.eye)); s.wrap = lerp(s.wrap, 0.12h, s.eye);
                    s.ear = saturate(i.color.a) * (1.0h - s.eye) * step(0.05h, _EarTransmission) * s.skin * smoothstep(0.05h, 0.16h, dot(albedo, half3(0.3h, 0.6h, 0.1h)));
                    // Throat and jaw fall into the collar's shade instead of glowing above it.
                    occlusion = lerp(1.0h, 0.72h + 0.28h * saturate(g.y * 1.6h + 1.25h), s.skin);
                #endif
                s.albedo = albedo * _BaseColor.rgb;
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(screen);
                half indirect = min(occlusion, ao.indirectAmbientOcclusion);
                half hemi = s.n.y * 0.5h + 0.5h;
                half3 floorLight = lerp(half3(0.15h, 0.13h, 0.12h), half3(0.22h, 0.27h, 0.34h), hemi) * _AmbientBoost;
                half3 color = s.albedo * (SampleSH(s.n) * 0.92h + floorLight) * indirect;

                Light m = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half direct = lerp(1.0h, occlusion, 0.35h) * ao.directAmbientOcclusion;
                color += Shade(m, s) * direct;
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0; inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = screen;
                    uint pixelLightCount = GetAdditionalLightsCount();
                    #if USE_CLUSTER_LIGHT_LOOP
                    for (uint li = 0u; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                        color += Shade(GetAdditionalLight(li, i.positionWS, half4(1, 1, 1, 1)), s) * direct;
                    #endif
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        color += Shade(GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)), s) * direct;
                    LIGHT_LOOP_END
                #endif
                // Cool predawn edge, only where the sky could reach.
                half rim = pow(1.0h - saturate(dot(s.n, s.v)), 4.0h) * (1.0h - 0.6h * s.skin);
                // Cornea and satin reflect the sky so they never go dead in shade.
                half3 mirror = SampleSH(reflect(-s.v, s.n));
                color += mirror * indirect * (s.eye * (0.05h + 0.45h * rim) + s.satin * (0.08h + 0.35h * rim) * (s.albedo * 2.0h + 0.1h));
                color += _RimColor.rgb * (rim * _RimStrength * (0.15h + 0.85h * hemi) * indirect) * saturate(Luminance(SampleSH(half3(0, 1, 0))) * 3.0h);
                return half4(MixFog(color, i.fog), 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local _TAILORED
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            TEXTURE2D_ARRAY(_PeopleHair); SAMPLER(sampler_PeopleHair);
            struct V { float4 p : SV_POSITION; float3 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float3 n : NORMAL, float3 uv : TEXCOORD0)
            {
                float3 w = TransformObjectToWorld(p.xyz), nw = TransformObjectToWorldNormal(n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 d = normalize(_LightPosition - w);
                #else
                float3 d = _LightDirection;
                #endif
                V o; o.p = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, nw, d))); o.uv = uv; return o;
            }
            half4 frag(V i) : SV_Target { CUT_HAIR(i.uv) return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _TAILORED
            TEXTURE2D_ARRAY(_PeopleHair); SAMPLER(sampler_PeopleHair);
            struct V { float4 p : SV_POSITION; float3 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float3 uv : TEXCOORD0) { V o; o.p = TransformObjectToHClip(p.xyz); o.uv = uv; return o; }
            half frag(V i) : SV_Target { CUT_HAIR(i.uv) return i.p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _TAILORED
            TEXTURE2D_ARRAY(_PeopleHair); SAMPLER(sampler_PeopleHair);
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 uv : TEXCOORD1; };
            V vert(float4 p : POSITION, float3 n : NORMAL, float3 uv : TEXCOORD0) { V o; o.p = TransformObjectToHClip(p.xyz); o.n = TransformObjectToWorldNormal(n); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target { CUT_HAIR(i.uv) return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
