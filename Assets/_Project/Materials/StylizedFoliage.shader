// Follaje de tarjetas (copas de arboles, arbustos, flores): atlas pintado con fondo transparente (recorte de alfa), doble
// cara y la misma luz suave que StylizedLit (sin bandas toon desde sin-celshading). Las normales vienen de la malla (FoliageCards: esfera de la copa), asi
// el volumen se pinta suave aunque sean planos. Vaiven con el viento de ambiente (mismos globales que el pasto) y un poco
// de luz que atraviesa las hojas a contraluz. Apto Quest (sin transparencia ni texturas de camara).
Shader "SpellSimulator/StylizedFoliage"
{
    Properties
    {
        _BaseMap ("Atlas (albedo + alfa)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha cutoff", Range(0.05, 0.95)) = 0.5
        _ShadowTint ("Shadow Tint", Color) = (0.8, 0.78, 0.9, 1)
        _ShadowSaturation ("Shadow Saturation", Range(0.5, 2)) = 1.15
        _SelfShadow ("Received shadow strength", Range(0, 1)) = 0.75
        _Translucency ("Back light through leaves", Range(0, 1)) = 0.35
        _RimStrength ("Rim", Range(0, 1)) = 0.12
        _WindSway ("Wind sway (m en la punta)", Range(0, 0.5)) = 0.12
        _WindHeight ("Wind height ref (m sobre el suelo)", Range(0.1, 12)) = 5
        _Flutter ("Leaf flutter (m)", Range(0, 0.15)) = 0.03
        _ErodeTex ("Erosion mask (polvo, 2x2)", 2D) = "black" {}
        _Erode ("Erosion", Range(0, 1.5)) = 0
        // 1 = se quema con el pasto (flores): donde GrassFire quemó el suelo se tuesta y se consume (piedras-flores14).
        _GroundBurn ("Burns with the grass (flowers)", Range(0, 1)) = 0
        // revision-pc1: las tarjetas chicas (flores) se borran de lejos (x empieza, y ya no se ven, en m; y = 0 = nunca).
        _FarFade ("Far fade start/end m (flores)", Vector) = (0, 0, 0, 0)
        // spacewarp (KI-253): 0 = el material no aporta vectores de movimiento (Application SpaceWarp).
        [HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
            half4 _ShadowTint;
            float _ShadowSaturation;
            float _SelfShadow;
            float _Translucency;
            float _RimStrength;
            float _WindSway;
            float _WindHeight;
            float _Flutter;
            float _Erode;
            float _GroundBurn;
            float4 _FarFade;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_ErodeTex); SAMPLER(sampler_ErodeTex);

        // Viento de ambiente (AmbientWind): ver StylizedLit.
        float4 _AmbientWind;
        float4 _AmbientGroundRect;
        TEXTURE2D(_AmbientGroundTex);
        SAMPLER(sampler_AmbientGroundTex);

        float3 ApplyFoliageWind(float3 positionWS)
        {
            float t = _AmbientWind.w;
            float gust = _AmbientWind.y;
            float2 dir = _AmbientWind.xz;
            UNITY_BRANCH
            if (_WindSway > 0.0)
            {
                float2 uv = (positionWS.xz - _AmbientGroundRect.xy) * _AmbientGroundRect.zw;
                float ground = SAMPLE_TEXTURE2D_LOD(_AmbientGroundTex, sampler_AmbientGroundTex, uv, 0).r;
                float h = saturate((positionWS.y - ground) / _WindHeight);
                float weight = h * h;
                // Fase por objeto (toda la copa se mueve junta) y un poco por posicion (no es rigida).
                float3 origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float phase = dot(origin.xz, float2(0.37, 0.23)) + dot(positionWS.xz, float2(0.05, 0.04));
                float wave = sin(t * 1.3 + phase) * 0.7 + sin(t * 2.9 + phase * 1.7) * 0.3;
                float2 side = float2(-dir.y, dir.x);
                float push = 0.35 + 0.65 * gust + wave * (0.3 + 0.25 * gust);
                float2 offset = (dir * push + side * wave * 0.25) * (weight * _WindSway);
                positionWS.xz += offset;
                positionWS.y -= dot(offset, offset) * 0.5 / max(_WindHeight * max(h, 0.05), 0.05);
            }
            // Temblor chico de cada tarjeta (hojas que se agitan), mas fuerte en las rafagas.
            float3 p = positionWS * 1.7;
            positionWS += float3(sin(t * 4.1 + p.y + p.z), sin(t * 3.3 + p.x) * 0.5, sin(t * 3.7 + p.x + p.y)) * _Flutter * (0.5 + gust);
            return positionWS;
        }

        // Erosion (polvo pintado, 2x2 como el atlas de hojas): resta alfa y abre huecos naturales. La celda de polvo de cada
        // tarjeta viaja en el alfa del color de vertice (0..1 -> celda 0..3), asi dos tarjetas iguales no tienen los mismos huecos.
        half Erode(half alpha, float2 uv, float cell)
        {
            UNITY_BRANCH
            if (_Erode > 0.0)
            {
                float c = floor(saturate(cell) * 3.999);
                float2 offset = float2(fmod(c, 2.0), floor(c * 0.5)) * 0.5;
                half e = SAMPLE_TEXTURE2D(_ErodeTex, sampler_ErodeTex, frac(uv + offset)).r;
                alpha -= e * _Erode;
            }
            return alpha;
        }

        // Flores de lejos (revision-pc1, captura del Quest desde la terraza): una tarjeta de 20 cm a 30 m mide pocos pixeles y en los
        // mips chicos del atlas el recorte de alfa la deja como una mancha amarilla dentada mas grande que la flor. De 0 (cerca) a 1
        // (mas alla de _FarFade.y); el umbral de recorte sube con eso y la flor se achica hasta desaparecer.
        half FarFade(float3 positionWS)
        {
            return _FarFade.y > 0.0 ? (half)smoothstep(_FarFade.x, _FarFade.y, distance(positionWS, GetCameraPositionWS())) : (half)0.0;
        }

        half CutoffAt(half fade)
        {
            return lerp(_Cutoff, (half)1.001, fade);
        }

        half SampleAlpha(float3 uvCell)
        {
            half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvCell.xy).a * _BaseColor.a;
            return Erode(a, uvCell.xy, uvCell.z);
        }

        struct DepthAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct DepthVaryings
        {
            float4 positionCS : SV_POSITION;
            float4 uv : TEXCOORD0;   // xy atlas, z celda de erosion, w FarFade
            float3 normalWS : TEXCOORD1;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        DepthVaryings DepthVert(DepthAttributes input)
        {
            DepthVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            float3 positionWS = ApplyFoliageWind(TransformObjectToWorld(input.positionOS.xyz));
            output.positionCS = TransformWorldToHClip(positionWS);
            output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), input.color.a, FarFade(positionWS));
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }

        half DepthFrag(DepthVaryings input) : SV_Target
        {
            clip(SampleAlpha(input.uv.xyz) - CutoffAt(input.uv.w));
            return input.positionCS.z;
        }

        half4 NormalsFrag(DepthVaryings input) : SV_Target
        {
            clip(SampleAlpha(input.uv.xyz) - CutoffAt(input.uv.w));
            float3 n = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
            float2 octNormalWS = PackNormalOctQuadEncode(n);
            float2 remapped = saturate(octNormalWS * 0.5 + 0.5);
            return half4(PackFloat2To888(remapped), 0.0);
            #else
            return half4(n, 0.0);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _GRASS_BURN
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"   // luz26c
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BurntGround.hlsl"
            #include "ProbeAmbient.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 uv : TEXCOORD2;
                float fog : TEXCOORD3;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = ApplyFoliageWind(TransformObjectToWorld(input.positionOS.xyz));
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = float3(TRANSFORM_TEX(input.uv, _BaseMap), input.color.a);
                output.color = half4(input.color.rgb * _BaseColor.rgb, _BaseColor.a);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy);
                half alpha = Erode(tex.a * input.color.a, input.uv.xy, input.uv.z);
                clip(alpha - CutoffAt(FarFade(input.positionWS)));
                half3 albedo = tex.rgb * input.color.rgb;
                float3 n = normalize(input.normalWS);
                #if defined(_GRASS_BURN)
                [branch]
                if (_GroundBurn > 0.5)
                {
                    // Flores sobre pasto quemado (GrassFire): se tuestan y se consumen, cada tarjeta a su ritmo (uv.z = celda de erosión).
                    float burnt = GrassBurnAmount(input.positionWS);
                    clip(0.8 - burnt - (input.uv.z - 0.5) * 0.3);
                    albedo = lerp(albedo, half3(0.03, 0.025, 0.02), saturate(burnt * 1.8));
                }
                #endif

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light light = GetMainLight(shadowCoord);
                float ndl = saturate(dot(n, light.direction));
                // sin-celshading: luz suave (antes 3 bandas toon; con 3 bandas el brillo medio y el de una cara a 42° de sol son los mismos).
                float shadow = lerp(1.0, light.shadowAttenuation, _SelfShadow);
                float lit = ndl * shadow;

                half3 ambient = StylizedAmbient(input.positionWS, n, input.positionCS);   // luz26c: APV en el bosque
                half3 shade = albedo * ambient * _ShadowTint.rgb;
                half shadeLum = dot(shade, half3(0.299, 0.587, 0.114));
                shade = max(0, lerp(shadeLum.xxx, shade, _ShadowSaturation));
                half3 col = lerp(shade, albedo * light.color, lit);

                // Contraluz: el sol atraviesa las hojas del borde que mira a la camara.
                float3 view = normalize(GetWorldSpaceViewDir(input.positionWS));
                float back = pow(saturate(dot(view, -light.direction)), 4.0) * (1.0 - ndl * 0.5);
                col += albedo * light.color * back * _Translucency * shadow;

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light extra = GetAdditionalLight(lightIndex, input.positionWS);
                    col += albedo * extra.color * extra.distanceAttenuation * saturate(dot(n, extra.direction) * 0.8 + 0.2);
                LIGHT_LOOP_END
                #endif

                float fresnel = 1 - saturate(dot(n, view));
                col += pow(fresnel, 4) * _RimStrength * light.color * saturate(lit + 0.3);

                col = MixFog(col, input.fog);
                return half4(col, 1);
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

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            DepthVaryings ShadowVert(DepthAttributes input)
            {
                DepthVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = ApplyFoliageWind(TransformObjectToWorld(input.positionOS.xyz));
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), input.color.a, 0.0);
                output.normalWS = normalWS;
                return output;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }

        // spacewarp (KI-253): vectores de movimiento + profundidad para Application SpaceWarp (copas, arbustos, flores). Con el mismo
        // recorte de alfa que la profundidad (sin AlphaToMask: el buffer de movimiento no tiene MSAA). El viento se aplica igual al
        // cuadro actual y al anterior: profundidad exacta; el vaivén y el temblor de hojas (lentos, centímetros) quedan a medio ritmo.
        Pass
        {
            Name "XRMotionVectors"
            Tags { "LightMode" = "XRMotionVectors" }
            ColorMask RGBA
            Stencil { WriteMask 1 Ref 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex FoliageMotionVert
            #pragma fragment FoliageMotionFrag
            #pragma multi_compile_instancing
            #include "Include/SpaceWarpMotion.hlsl"

            struct FoliageMotionAttributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionOld : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct FoliageMotionVaryings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;   // como DepthVaryings: xy atlas, z celda de erosión, w FarFade
                float4 currentCS : TEXCOORD1;
                float4 prevCS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            FoliageMotionVaryings FoliageMotionVert(FoliageMotionAttributes input)
            {
                FoliageMotionVaryings output = (FoliageMotionVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = ApplyFoliageWind(TransformObjectToWorld(input.positionOS.xyz));
                float3 prevOS = SpaceWarpPrevPositionOS(input.positionOS.xyz, input.positionOld);
                output.currentCS = SpaceWarpCurrentCS(positionWS);
                output.prevCS = SpaceWarpPrevCS(ApplyFoliageWind(SpaceWarpPrevObjectToWorld(prevOS)));
                output.positionCS = output.currentCS;
                output.uv = float4(TRANSFORM_TEX(input.uv, _BaseMap), input.color.a, FarFade(positionWS));
                return output;
            }

            float4 FoliageMotionFrag(FoliageMotionVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                clip(SampleAlpha(input.uv.xyz) - CutoffAt(input.uv.w));
                return SpaceWarpOutput(input.currentCS, input.prevCS);
            }
            ENDHLSL
        }
    }
}
