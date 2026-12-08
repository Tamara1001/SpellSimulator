// Cortina de las barreras magicas del tutorial (barreras14, Tamara 2026-12-08: «parecen cilindros violetas»). Va entre los barrotes de luz:
// un velo aditivo con runas que suben, ondas que suben, chispas suaves que flotan hacia arriba, brillo al pie y borde por fresnel.
// Todo procedural (sin texturas ni particulas de CPU): un solo pase aditivo, pensado para el Quest.
// Malla (Rendering/MagicCurtainMesh): uv0 = (metros a lo largo, metros de alto, alto 0..1, largo 0..1; 0,5 si es un anillo cerrado).
// Sin tonemapping (_GlowLdr = 1, la pone Rendering/LdrGlow por camara: visor, WebGL en Media) el color se comprime con 1 - e^-x
// en vez de recortarse, igual que los brillos de StylizedLit; con HDR + post-proceso queda tal cual y lo baja el tonemapping.
Shader "SpellSimulator/MagicBarrier"
{
    Properties
    {
        _Color ("Color del velo", Color) = (0.62, 0.36, 1.0, 1)
        _CoreColor ("Color de runas y chispas", Color) = (1.0, 0.86, 1.0, 1)
        _Intensity ("Intensidad", Range(0, 3)) = 1
        _Veil ("Velo (fondo)", Range(0, 1)) = 0.16
        _WaveFreq ("Ondas por metro (rad)", Float) = 5.5
        _WaveSpeed ("Velocidad de las ondas", Float) = 2.4
        _RuneDensity ("Runas por metro", Float) = 1.8
        _RuneSpeed ("Velocidad de subida de las runas (m/s)", Float) = 0.32
        _RuneAmount ("Cantidad de runas", Range(0, 1)) = 0.38
        _RuneGlow ("Brillo de las runas", Range(0, 3)) = 1.1
        _Fresnel ("Borde (fresnel)", Range(0, 3)) = 0.9
        _FootGlow ("Brillo al pie", Range(0, 3)) = 0.9
        _Sparks ("Chispas", Range(0, 3)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _CoreColor;
                half _Intensity;
                half _Veil;
                float _WaveFreq;
                float _WaveSpeed;
                float _RuneDensity;
                float _RuneSpeed;
                half _RuneAmount;
                half _RuneGlow;
                half _Fresnel;
                half _FootGlow;
                half _Sparks;
            CBUFFER_END

            // Global de LdrGlow (la misma que usa StylizedLit): 1 = esta camara no hace tonemapping.
            half _GlowLdr;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = (half3)TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            // Trazo de un segmento a..b con ancho w (1 adentro, 0 afuera, borde suave).
            half Seg(float2 p, float2 a, float2 b, half w)
            {
                float2 pa = p - a, ba = b - a;
                float t = saturate(dot(pa, ba) / dot(ba, ba));
                float d = length(pa - ba * t);
                return 1.0h - smoothstep(w * 0.45h, w, (half)d);
            }

            // Runa tipo futhark: un palo vertical y hasta cuatro ramas que elige el azar de la celda.
            half Glyph(float2 f, float h)
            {
                float2 q = (f - 0.5) * float2(1.0 / 0.30, 1.0 / 0.40);   // la runa ocupa 60 % x 80 % de la celda: q en [-1, 1]
                const half w = 0.2h;
                float h1 = frac(h * 7.13), h2 = frac(h * 13.7), h3 = frac(h * 29.3), h4 = frac(h * 51.9);
                float s1 = h1 > 0.5 ? 1.0 : -1.0, s2 = h3 > 0.5 ? 1.0 : -1.0;
                half g = Seg(q, float2(0, -1), float2(0, 1), w);
                g = max(g, Seg(q, float2(0, 0.95), float2(0.8 * s1, 0.35), w) * step(0.25, h1));
                g = max(g, Seg(q, float2(0, 0.25), float2(0.8 * s2, -0.35), w) * step(0.45, h2));
                g = max(g, Seg(q, float2(-0.7, -0.15), float2(0.7, 0.35), w) * step(0.7, h3));
                g = max(g, Seg(q, float2(0.85 * s1, -1), float2(0.85 * s1, 1), w) * step(0.8, h4));
                return g;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 m = input.uv.xy;            // metros
                half hN = (half)input.uv.z, sN = (half)input.uv.w;
                float t = _Time.y;

                // Mascaras: el velo nace en el pie y se disuelve hacia arriba; se apaga en los extremos de una cortina abierta.
                half rise = smoothstep(0.0h, 0.06h, hN) * (1.0h - smoothstep(0.55h, 1.0h, hN));
                half ends = smoothstep(0.0h, 0.07h, sN) * (1.0h - smoothstep(0.93h, 1.0h, sN));
                half foot = exp(-hN * 9.0h);

                // Ondas: bandas que suben, onduladas a lo largo.
                half wave = (half)(0.5 + 0.5 * sin(m.y * _WaveFreq - t * _WaveSpeed + sin(m.x * 1.3 + t * 0.7) * 1.5));
                wave = wave * wave * wave;

                // Borde: fresnel (la cortina vista de canto brilla, el contorno del anillo de la terraza se marca).
                half3 v = (half3)GetWorldSpaceNormalizeViewDir(input.positionWS);
                half ndv = abs(dot(normalize(input.normalWS), v));
                half fres = 1.0h - ndv;
                fres = fres * fres * fres;

                // Runas que suben: grilla en metros que se desplaza hacia arriba, filas alternadas corridas media celda.
                float2 rp = float2(m.x, m.y - t * _RuneSpeed) * _RuneDensity;
                rp.x += floor(rp.y) * 0.5;
                float2 cell = floor(rp);
                float h = Hash21(cell);
                half rune = Glyph(frac(rp), h) * step(1.0 - _RuneAmount, h);
                rune *= (half)(0.55 + 0.45 * sin(t * 1.7 + h * 40.0));
                rune *= smoothstep(0.03h, 0.18h, hN) * (1.0h - smoothstep(0.7h, 0.95h, hN));

                // Chispas: puntos suaves que flotan hacia arriba con un vaiven y titilan.
                float2 sp = float2(m.x * 2.6, m.y * 2.6 - t * 0.55);
                float2 sc = floor(sp);
                float r1 = Hash21(sc + 17.0), r2 = Hash21(sc + 31.0);
                float2 center = 0.2 + 0.6 * float2(r1, r2) + float2(sin(t * 1.3 + r1 * 6.28) * 0.12, 0);
                half d = (half)length(frac(sp) - center);
                half spark = smoothstep(0.16h, 0.0h, d);
                spark = spark * spark * step(0.45, r2) * (half)(0.5 + 0.5 * sin(t * 3.1 + r1 * 20.0));
                spark *= smoothstep(0.0h, 0.1h, hN) * (1.0h - smoothstep(0.6h, 1.0h, hN));

                half pulse = 0.9h + 0.1h * (half)sin(t * 1.4);
                half veil = (_Veil + 0.3h * wave) * rise + foot * _FootGlow + fres * _Fresnel * (0.35h + 0.65h * rise);
                half3 col = _Color.rgb * (veil + rune * _RuneGlow * 0.6h + spark * _Sparks * 0.5h)
                          + _CoreColor.rgb * (rune * _RuneGlow * 0.5h + spark * _Sparks * 0.6h);
                col *= ends * pulse * _Intensity;

                col = lerp(col, 1.0h - exp(-max(col, 0.0h)), _GlowLdr);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
