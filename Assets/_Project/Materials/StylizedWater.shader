// Agua estilizada para URP (apta Quest), look anime: celeste claro segun la profundidad, lineas de espuma pintadas
// (tex_water_foam_lines) que se mueven y se deforman con ruido, linea blanca doble en la orilla, destellos del sol y
// ondas por impacto calculadas analiticamente en el fragmento (sin render textures). WaterVolume carga hasta 16 ondas
// en _Ripples: (x, z en mundo, tiempo de inicio en _Time.y, fuerza).
// La profundidad sale de _ShoreTex: la altura del terreno bajo el agua horneada por WaterShore (no usa la textura de
// profundidad de la camara, que Quest no tiene).
Shader "SpellSimulator/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow", Color) = (0.62, 0.9, 0.95, 0.55)
        _DeepColor ("Deep", Color) = (0.28, 0.66, 0.86, 0.88)
        _FoamColor ("Foam", Color) = (0.95, 0.99, 1, 1)
        _DepthRange ("Depth for deep color (m)", Range(0.2, 6)) = 2.2
        _WaveHeight ("Wave Height", Range(0, 0.2)) = 0.03
        _WaveLength ("Wave Length", Range(0.5, 10)) = 2.5
        _WaveSpeed ("Wave Speed", Range(0, 3)) = 0.6
        _RippleSpeed ("Ripple Speed (m/s)", Range(0.2, 5)) = 1.4
        _RippleWidth ("Ripple Width (m)", Range(0.02, 0.5)) = 0.12
        _RippleLife ("Ripple Life (s)", Range(0.3, 5)) = 2

        [Header(Foam lines)]
        _FoamTex ("Foam lines (white on black)", 2D) = "black" {}
        _FoamTile ("Foam tile (m)", Float) = 7
        _FoamSpeed ("Foam speed", Range(0, 0.2)) = 0.025
        _FoamOpen ("Foam in open water", Range(0, 1)) = 0.35
        _FoamNearShore ("Foam near shore (m deep)", Range(0.1, 4)) = 1.4
        _NoiseTex ("Noise", 2D) = "gray" {}
        _NoiseTile ("Noise tile (m)", Float) = 9
        _Distortion ("Noise distortion", Range(0, 0.3)) = 0.08

        [Header(Shore)]
        _ShoreTex ("Shore heights (WaterShore)", 2D) = "black" {}
        _ShoreRect ("Shore rect (minX, minZ, 1/sizeX, 1/sizeZ)", Vector) = (0, 0, 0, 0)
        _ShoreWidth ("Shore line (m deep)", Range(0.02, 0.6)) = 0.16
        _ShoreSecond ("Second line (m deep)", Range(0.05, 1.5)) = 0.42

        [Header(Sparkles)]
        _SparkleStrength ("Sparkles", Range(0, 3)) = 1.2
        _SparkleTile ("Sparkle tile (m)", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #define MAX_RIPPLES 16
            #define RIPPLES_MID 8
            #define RIPPLES_FAR 4

            // Tramos de distancia para culling de ondas analiticas (VFX-05).
            // - Cerca (<= kDistMid): hasta 16 ondas; ondas 8..15 se atenuan suavemente entre kDistMidFade y kDistMid.
            // - Medio (kDistMid..kDistFar): 8 ondas; ondas 4..7 se atenuan entre kDistFarFade y kDistFar.
            // - Lejos (kDistFar..kDistCull): 4 ondas; ondas 0..3 se atenuan entre kDistCullFade y kDistCull.
            // - Fuera (> kDistCull): 0 ondas (corte completo de bucle, costo cero).
            static const float kDistNear     = 12.0;
            static const float kDistMidFade  = 15.0;
            static const float kDistMid      = 20.0;
            static const float kDistFarFade  = 26.0;
            static const float kDistFar      = 32.0;
            static const float kDistCullFade = 38.0;
            static const float kDistCull     = 45.0;
            /// Los destellos se apagan lejos (en VR titilan si son mas chicos que un pixel).
            static const float kSparkleFar   = 30.0;

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _DepthRange;
                float _WaveHeight;
                float _WaveLength;
                float _WaveSpeed;
                float _RippleSpeed;
                float _RippleWidth;
                float _RippleLife;
                float _FoamTile;
                float _FoamSpeed;
                float _FoamOpen;
                float _FoamNearShore;
                float _NoiseTile;
                float _Distortion;
                float4 _ShoreRect;
                float _ShoreWidth;
                float _ShoreSecond;
                float _SparkleStrength;
                float _SparkleTile;
            CBUFFER_END

            TEXTURE2D(_FoamTex); SAMPLER(sampler_FoamTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            TEXTURE2D(_ShoreTex); SAMPLER(sampler_ShoreTex);

            float4 _Ripples[MAX_RIPPLES];
            float _RippleCount;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // Dos trenes de olas cruzados: altura y pendiente.
            float2 Waves(float2 xz, out float height)
            {
                float k = 6.2831853 / _WaveLength;
                float t = _Time.y * _WaveSpeed;
                float a = xz.x * k + t;
                float b = (xz.x * 0.6 + xz.y * 0.8) * k * 1.3 - t * 1.2;
                height = _WaveHeight * (sin(a) + 0.6 * sin(b));
                return _WaveHeight * k * float2(cos(a) + 0.6 * 0.6 * 1.3 * cos(b), 0.6 * 0.8 * 1.3 * cos(b));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 ws = TransformObjectToWorld(input.positionOS.xyz);
                float h;
                Waves(ws.xz, h);
                ws.y += h;
                output.positionWS = ws;
                output.positionCS = TransformWorldToHClip(ws);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // Evalua una onda de impacto individual con peso de atenuacion por distancia.
            void AccumulateRipple(int i, int count, float3 positionWS, float weight, inout float foam, inout float2 slope)
            {
                if (i >= count || weight <= 0.0001) return;
                float4 r = _Ripples[i];
                float age = _Time.y - r.z;
                if (age < 0 || age > _RippleLife) return;
                float2 delta = positionWS.xz - r.xy;
                float d = length(delta);
                float front = age * _RippleSpeed;
                float ring = exp(-pow((d - front) / _RippleWidth, 2));
                float fade = (1 - age / _RippleLife) * r.w * weight;
                foam += ring * fade;
                slope += (d > 1e-3 ? delta / d : 0) * ring * fade * 0.6 * cos((d - front) * 25);
            }

            // Profundidad (m) bajo este punto; fuera del rectangulo horneado se toma como agua honda.
            float WaterDepth(float3 positionWS)
            {
                float2 uv = (positionWS.xz - _ShoreRect.xy) * _ShoreRect.zw;
                if (_ShoreRect.z <= 0 || any(uv < 0) || any(uv > 1)) return 100;
                float ground = SAMPLE_TEXTURE2D(_ShoreTex, sampler_ShoreTex, uv).r;
                return positionWS.y - ground;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 pos = input.positionWS;
                float t = _Time.y;
                float h;
                float2 slope = Waves(pos.xz, h);

                // Ondas de impacto: anillos con culling por distancia y atenuacion suave (VFX-05).
                float foam = 0;
                int count = (int)_RippleCount;
                float camDist = distance(_WorldSpaceCameraPos, pos);

                [branch]
                if (count > 0 && camDist < kDistCull)
                {
                    [branch]
                    if (camDist > kDistFar)
                    {
                        float wFade = saturate((kDistCull - camDist) / (kDistCull - kDistCullFade));
                        [unroll]
                        for (int i = 0; i < RIPPLES_FAR; i++)
                            AccumulateRipple(i, count, pos, wFade, foam, slope);
                    }
                    else if (camDist > kDistMid)
                    {
                        float wFade = saturate((kDistFar - camDist) / (kDistFar - kDistFarFade));
                        [unroll]
                        for (int i = 0; i < RIPPLES_MID; i++)
                        {
                            float w = (i >= RIPPLES_FAR) ? wFade : 1.0;
                            AccumulateRipple(i, count, pos, w, foam, slope);
                        }
                    }
                    else
                    {
                        float wFade = saturate((kDistMid - camDist) / (kDistMid - kDistMidFade));
                        [unroll]
                        for (int i = 0; i < MAX_RIPPLES; i++)
                        {
                            float w = (i >= RIPPLES_MID) ? wFade : 1.0;
                            AccumulateRipple(i, count, pos, w, foam, slope);
                        }
                    }
                }

                // Ruido lento: deforma las lineas de espuma y la orilla para que nada se vea como un patron fijo.
                float2 noiseUV = pos.xz / _NoiseTile;
                half n1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV + float2(t * 0.011, t * 0.007)).r;
                half n2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, noiseUV * 1.7 - float2(t * 0.009, -t * 0.013)).r;
                float2 warp = (float2(n1, n2) - 0.5) * _Distortion;

                float depth = WaterDepth(pos);
                float shore = 1 - saturate(depth / _FoamNearShore);   // 1 en la costa, 0 en lo hondo

                // Dos capas de las lineas pintadas, a distinta escala y direccion: se cruzan y nunca repiten igual.
                float2 foamUV = pos.xz / _FoamTile + warp;
                half f1 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, foamUV + float2(t, t * 0.6) * _FoamSpeed).r;
                half f2 = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, foamUV * 0.73 + float2(-t * 0.7, t * 0.45) * _FoamSpeed + 0.37).r;
                half lines = smoothstep(0.45, 0.8, max(f1, f2 * 0.85));
                lines *= lerp(_FoamOpen, 1, shore) * lerp(0.6, 1.15, n1);

                // Orilla: una linea blanca pegada a la costa y otra mas fina un poco adentro que respira.
                float wobble = (n2 - 0.5) * 0.12;
                half shoreLine = 1 - smoothstep(_ShoreWidth * 0.6, _ShoreWidth, depth + wobble);
                float second = _ShoreSecond + sin(t * 1.3 + n1 * 6.0) * 0.05;
                half shoreLine2 = (1 - smoothstep(0.0, 0.05, abs(depth + wobble - second))) * 0.8;
                half edge = max(shoreLine, shoreLine2) * step(0.0, depth + 0.05);

                // Color: claro en lo playo, mas azul en lo hondo y mirando de costado.
                float3 normal = normalize(float3(-slope.x, 1, -slope.y));
                float3 view = normalize(GetWorldSpaceViewDir(pos));
                float fresnel = pow(1 - saturate(dot(normal, view)), 3);
                half4 col = lerp(_ShallowColor, _DeepColor, saturate(saturate(depth / _DepthRange) * 0.85 + fresnel * 0.35));

                Light light = GetMainLight();
                float3 halfDir = normalize(light.direction + view);
                float specCore = pow(saturate(dot(normal, halfDir)), 120) * 1.5;
                col.rgb += specCore * light.color;

                // Destellos: puntos del ruido que caen en el reflejo del sol (la franja brillante de la referencia).
                float glow = pow(saturate(dot(normal, halfDir)), 18);
                half g1 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, pos.xz / _SparkleTile + float2(t * 0.05, 0)).r;
                half g2 = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, pos.xz / (_SparkleTile * 0.77) - float2(0, t * 0.04)).r;
                half sparkle = smoothstep(0.34, 0.4, g1 * g2) * glow * _SparkleStrength * saturate((kSparkleFar - camDist) / 8.0);
                col.rgb += sparkle * light.color;

                half white = saturate(max(max(lines, edge), saturate(foam) * lerp(0.75, 1.2, n2)));
                col.rgb = lerp(col.rgb, _FoamColor.rgb, white);
                col.a = saturate(lerp(col.a, _FoamColor.a, white) + sparkle);
                col.rgb = MixFog(col.rgb, input.fog);
                return col;
            }
            ENDHLSL
        }
    }
}
