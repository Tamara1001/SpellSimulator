// Fuego estilizado continuo (tecnica "mascara + ruido que sube"): en vez de cuadros de animacion, cada particula es una
// lamina vertical con la silueta pintada (_MaskTex, blanca sobre negro) que un ruido procedural en movimiento ondula
// (distorsion) y come por los bordes (erosion), mas fuerte arriba. Nunca se repite ni salta: se ve fluido y, con laminas
// anchas encimadas, forma una alfombra de fuego continua. Color por rampa: borde -> cuerpo -> nucleo, puntas rojas.
// Cada particula se desfasa con su numero estable al azar (Custom Vertex Streams: UV, StableRandom.x, AgePercent en
// TEXCOORD0.xyzw; los arma BurnEffect). Alfa (no aditivo) + _Intensity > 1: solido y brilla con el bloom. Barato en Quest
// (dos octavas de ruido de valor, una muestra de textura).
Shader "SpellSimulator/FireSheet"
{
    Properties
    {
        _MaskTex ("Flame Mask (white on black)", 2D) = "white" {}
        _ColorEdge ("Edge", Color) = (1, 0.36, 0.05, 1)
        _ColorBody ("Body", Color) = (1, 0.72, 0.2, 1)
        _ColorCore ("Core", Color) = (1, 0.98, 0.85, 1)
        _ColorTip ("Tips", Color) = (1, 0.16, 0.04, 1)
        _TipStart ("Tips start (0-1 height)", Range(0, 1)) = 0.55
        _Intensity ("Intensity", Range(0, 4)) = 1.25
        _NoiseScale ("Noise scale (x, y)", Vector) = (2.2, 1.6, 0, 0)
        _ScrollSpeed ("Rise speed", Range(0, 4)) = 1.3
        _Erosion ("Erosion (eaten edges)", Range(0, 2)) = 1.15
        _Distortion ("Wobble", Range(0, 0.5)) = 0.14
        _Softness ("Edge softness", Range(0.01, 0.6)) = 0.12
        _CoreStart ("Core start", Range(0, 1)) = 0.72
        _SideFade ("Side fade (masks that touch the edges)", Range(0.001, 0.5)) = 0.12
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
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
                float4 _MaskTex_ST;
                float4 _ColorEdge;
                float4 _ColorBody;
                float4 _ColorCore;
                float4 _ColorTip;
                float _TipStart;
                float _Intensity;
                float4 _NoiseScale;
                float _ScrollSpeed;
                float _Erosion;
                float _Distortion;
                float _Softness;
                float _CoreStart;
                float _SideFade;
            CBUFFER_END

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0; // xy = uv, z = random estable, w = edad 0-1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash21(float2 q)
            {
                q = frac(q * float2(123.34, 456.21));
                q += dot(q, q + 45.32);
                return frac(q.x * q.y);
            }

            float VNoise(float2 q)
            {
                float2 i = floor(q);
                float2 f = frac(q);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv.xy;
                float rnd = input.uv.z;
                float t = _Time.y * _ScrollSpeed + rnd * 37.0;

                // Dos octavas de ruido que suben; desfasadas por particula para que ninguna lamina sea igual.
                float2 q = float2(uv.x * _NoiseScale.x + rnd * 13.7, uv.y * _NoiseScale.y - t);
                float n1 = VNoise(q);
                float n2 = VNoise(q * 2.13 + float2(5.2, -t * 0.6));
                float n = n1 * 0.65 + n2 * 0.35;

                // Ondulacion: la punta se mece mas que la base (la base queda plantada).
                float sway = uv.y * uv.y;
                float2 duv = uv + float2((n2 - 0.5) * _Distortion * 2.0, (n1 - 0.5) * _Distortion) * sway;
                float m = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, duv).r;

                // Erosion: el ruido come la silueta desde arriba y por los bordes -> jirones que suben y se cortan.
                float e = m - (1.0 - n) * _Erosion * (0.1 + 1.3 * uv.y);
                float alpha = smoothstep(0.0, _Softness, e);
                // La base se funde con el suelo (sin corte recto) aunque la lamina quede un poco enterrada.
                alpha *= smoothstep(0.0, 0.14, uv.y);
                alpha *= smoothstep(0.0, _SideFade, uv.x) * smoothstep(0.0, _SideFade, 1.0 - uv.x); // costados suaves (mascaras anchas)

                // Rampa de calor: adentro de la silueta y abajo es mas caliente (nucleo blanco bajo, puntas naranjas/rojas).
                float heat = saturate(e) * (1.05 - 0.75 * uv.y) + (n - 0.5) * 0.25;
                heat *= lerp(0.65, 1.0, smoothstep(0.08, 0.3, uv.y)); // sin franja blanca pegada al suelo
                float3 col = lerp(_ColorEdge.rgb, _ColorBody.rgb, smoothstep(0.05, 0.35, heat));
                col = lerp(col, _ColorCore.rgb, smoothstep(_CoreStart, 1.0, heat));
                col = lerp(col, _ColorTip.rgb, smoothstep(_TipStart, 1.0, uv.y) * (1.0 - smoothstep(_CoreStart, 1.0, heat)));

                return float4(col * input.color.rgb * _Intensity, alpha * input.color.a);
            }
            ENDHLSL
        }
    }
}
