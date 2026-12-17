// impostores (KI-253): árboles y rocas lejanos como fotos (hemi-octaedro de N×N vistas, horneadas por ImpostorBaker con su material real
// y el pase de tinta). Una malla por celda de 40 m (Map/Impostors): cada objeto son 4 vértices en su centro; el vértice elige el cuadro
// más cercano a la dirección al ojo y abre el cuadro perpendicular a esa vista. Luz suave como StylizedLit (N·L con curva, ambiente SH,
// sombra con tinte), sin sombras, sin luces extra, sin rim, sin pase de tinta: la tinta viene en el atlas (máscara en el alfa de las
// normales) y respeta el ajuste «Contornos». Misma cuenta que Scripts/Rendering/ImpostorMath.cs: si cambia una, cambia la otra.
// Globales (ImpostorField): _ImpostorStart (0 = no se dibuja nada), _ImpostorFade, _ImpostorRadiusFactor; _InkOutlineOff (calidad).
Shader "SpellSimulator/Impostor"
{
    Properties
    {
        _Albedo ("Atlas color (alfa = cobertura)", 2D) = "black" {}
        _Normals ("Atlas normales (objeto) + tinta en alfa", 2D) = "bump" {}
        _Frames ("Cuadros por lado", Float) = 6
        _SlotsPerRow ("Lugares por fila", Float) = 4
        _Cutoff ("Alpha cutoff", Range(0.05, 0.95)) = 0.5
        _ShadowTint ("Shadow Tint", Color) = (0.78, 0.74, 0.92, 1)
        _ShadowSaturation ("Shadow Saturation", Range(0.5, 2)) = 1
        _LightCurve ("Light curve (exponente de N·L)", Range(0.5, 3)) = 1
        _InkColor ("Ink color", Color) = (0.118, 0.141, 0.2, 1)
        // spacewarp (KI-253): 0 = el material no aporta vectores de movimiento (Application SpaceWarp).
        [HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Frames;
            float _SlotsPerRow;
            half _Cutoff;
            half4 _ShadowTint;
            half _ShadowSaturation;
            half _LightCurve;
            half4 _InkColor;
        CBUFFER_END

        TEXTURE2D(_Albedo); SAMPLER(sampler_Albedo);
        TEXTURE2D(_Normals); SAMPLER(sampler_Normals);

        float _ImpostorStart;
        float _ImpostorFade;
        float _ImpostorRadiusFactor;
        float _InkOutlineOff;

        #define IMPOSTOR_MARGIN 1.06

        struct Attributes
        {
            float4 positionOS : POSITION;   // centro del objeto (la malla está en el origen del mundo)
            float4 corner : TEXCOORD0;      // xy esquina (-1..1), z radio (m), w giro en Y (rad)
            float4 slot : TEXCOORD1;        // x lugar en el atlas
            half4 color : COLOR;            // tinte relativo / 2
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            half4 tintFade : TEXCOORD1;     // rgb tinte, a opacidad del cambio
            half2 yawSC : TEXCOORD2;        // seno y coseno del giro
            float fog : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        // Centro entre los dos ojos: los dos eligen el mismo cuadro.
        float3 ImpostorEye()
        {
        #if defined(USING_STEREO_MATRICES)
            return (unity_StereoWorldSpaceCameraPos[0].xyz + unity_StereoWorldSpaceCameraPos[1].xyz) * 0.5;
        #else
            return _WorldSpaceCameraPos.xyz;
        #endif
        }

        float2 HemiOctEncode(float3 d)
        {
            d.y = max(d.y, 0.0);
            d /= max(abs(d.x) + d.y + abs(d.z), 1e-6);
            return float2(d.x + d.z, d.x - d.z) * 0.5 + 0.5;
        }

        float3 HemiOctDecode(float2 uv)
        {
            float2 p = uv * 2.0 - 1.0;
            float x = (p.x + p.y) * 0.5, z = (p.x - p.y) * 0.5;
            return normalize(float3(x, max(1.0 - abs(x) - abs(z), 0.0), z));
        }

        float3 RotY(float3 v, float s, float c) { return float3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); }

        // spacewarp (KI-253): también devuelve la posición en el mundo (el pase XRMotionVectors la usa para el cuadro anterior).
        Varyings ImpostorVertWS(Attributes input, out float3 positionWS)
        {
            Varyings output = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

            float3 center = TransformObjectToWorld(input.positionOS.xyz);
            float radius = input.corner.z;
            float s, c;
            sincos(input.corner.w, s, c);
            float3 eye = ImpostorEye();
            float dist = distance(eye, center);
            float start = _ImpostorStart > 0.0 ? max(_ImpostorStart, radius * _ImpostorRadiusFactor) : 1e9;
            float fade = saturate((dist - (start - _ImpostorFade)) / max(_ImpostorFade, 1e-3));

            // Cuadro más cercano a la dirección al ojo, en el espacio del objeto.
            float3 toEye = (eye - center) / max(dist, 1e-4);
            float3 viewOS = RotY(toEye, -s, c);
            float n = _Frames - 1.0;
            float2 cell = clamp(round(HemiOctEncode(viewOS) * n), 0.0, n);
            float3 d = HemiOctDecode(cell / n);
            float3 hint = abs(d.y) > 0.999 ? float3(0, 0, 1) : float3(0, 1, 0);
            float3 right = normalize(cross(hint, -d));
            float3 up = cross(-d, right);

            // Cerca del cambio (o con los impostores apagados) el cuadro se cierra en un punto: no cuesta píxeles.
            float open = fade > 0.0 ? 1.0 : 0.0;
            float3 offset = RotY(right * input.corner.x + up * input.corner.y, s, c) * radius * IMPOSTOR_MARGIN * open;
            positionWS = center + offset;
            output.positionCS = TransformWorldToHClip(positionWS);

            float slot = input.slot.x;
            float row = floor(slot / _SlotsPerRow);
            float col = slot - row * _SlotsPerRow;
            float total = _SlotsPerRow * _Frames;
            output.uv = (float2(col, row) * _Frames + cell + input.corner.xy * 0.5 + 0.5) / total;
            output.tintFade = half4(input.color.rgb * 2.0, fade);
            output.yawSC = half2(s, c);
            output.fog = ComputeFogFactorZ0ToFar(dist);
            return output;
        }

        Varyings ImpostorVert(Attributes input)
        {
            float3 positionWS;
            return ImpostorVertWS(input, positionWS);
        }

        // Ruido de gradiente intercalado: tramado estable en pantalla para el cambio real → impostor.
        half Dither(float2 pixel) { return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))); }

        // Cobertura + tinta; descarta lo vacío y el tramado del cambio. Devuelve la tinta (0..1).
        half ImpostorClip(Varyings input, out half4 albedo, out half4 normalInk)
        {
            albedo = SAMPLE_TEXTURE2D(_Albedo, sampler_Albedo, input.uv);
            normalInk = SAMPLE_TEXTURE2D(_Normals, sampler_Normals, input.uv);
            half inkOn = 1.0 - saturate(_InkOutlineOff);
            // «Finos» (0,5) pide más tinta en la máscara suave para contar: la línea sale más delgada.
            half ink = inkOn > 0.01 && normalInk.a > lerp(0.8, 0.5, inkOn) ? 1.0 : 0.0;
            clip(max(albedo.a - _Cutoff, ink - 0.5));
            clip(input.tintFade.a - Dither(input.positionCS.xy) - 1e-3);
            return ink;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardImpostor"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex ImpostorVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 albedo, normalInk;
                half ink = ImpostorClip(input, albedo, normalInk);

                half3 nOS = normalInk.rgb * 2.0 - 1.0;
                half3 n = normalize(RotY(nOS, input.yawSC.x, input.yawSC.y));
                half3 baseColor = albedo.rgb * input.tintFade.rgb;
                Light light = GetMainLight();
                half ndl = saturate(dot(n, light.direction));
                half lit = pow(ndl, _LightCurve);
                half3 shade = baseColor * SampleSH(n) * _ShadowTint.rgb;
                half shadeLum = dot(shade, half3(0.299, 0.587, 0.114));
                shade = max(0, lerp(shadeLum.xxx, shade, _ShadowSaturation));
                half3 col = lerp(shade, baseColor * light.color, lit);
                col = lerp(col, _InkColor.rgb, ink);
                return half4(MixFog(col, input.fog), 1);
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
            #pragma vertex ImpostorVert
            #pragma fragment frag
            #pragma multi_compile_instancing

            half frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 albedo, normalInk;
                ImpostorClip(input, albedo, normalInk);
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex ImpostorVert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half4 albedo, normalInk;
                ImpostorClip(input, albedo, normalInk);
                float3 n = normalize(RotY(normalInk.rgb * 2.0 - 1.0, input.yawSC.x, input.yawSC.y));
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormalWS = PackNormalOctQuadEncode(n);
                float2 remapped = saturate(octNormalWS * 0.5 + 0.5);
                return half4(PackFloat2To888(remapped), 0.0);
                #else
                return half4(n, 0.0);
                #endif
            }
            ENDHLSL
        }

        // spacewarp (KI-253): profundidad + movimiento de cámara de los impostores para Application SpaceWarp (sin esto, los árboles
        // lejanos tomarían la profundidad del cielo y «nadarían» al mover la cabeza). La malla está quieta en el mundo: el cuadro anterior
        // es el mismo punto con la matriz de vista anterior. Mismo recorte (cobertura, tinta, tramado del cambio) que la profundidad.
        Pass
        {
            Name "XRMotionVectors"
            Tags { "LightMode" = "XRMotionVectors" }
            ColorMask RGBA
            Stencil { WriteMask 1 Ref 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex MotionVert
            #pragma fragment MotionFrag
            #pragma multi_compile_instancing
            #include "Include/SpaceWarpMotion.hlsl"

            struct MotionVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 tintFade : TEXCOORD1;
                float4 currentCS : TEXCOORD2;
                float4 prevCS : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            MotionVaryings MotionVert(Attributes input)
            {
                MotionVaryings output = (MotionVaryings)0;
                float3 positionWS;
                Varyings v = ImpostorVertWS(input, positionWS);
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.currentCS = SpaceWarpCurrentCS(positionWS);
                output.prevCS = SpaceWarpPrevCS(positionWS);
                output.positionCS = output.currentCS;
                output.uv = v.uv;
                output.tintFade = v.tintFade;
                return output;
            }

            float4 MotionFrag(MotionVaryings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                Varyings v = (Varyings)0;
                v.positionCS = input.positionCS;
                v.uv = input.uv;
                v.tintFade = input.tintFade;
                half4 albedo, normalInk;
                ImpostorClip(v, albedo, normalInk);
                return SpaceWarpOutput(input.currentCS, input.prevCS);
            }
            ENDHLSL
        }
    }
}
