// Particula de hechizo para URP: disco suave procedural (sin textura) tenido por el color de vertice.
// _Additive = 1: brillo aditivo (fuego, luz). 0: alfa (agua, tierra, viento, humo). Barato en Quest.
// _Shape: 0 disco suave, 1 gota (borde claro y brillo), 2 bocanada toon (polvo: arriba clara, borde nitido), 3 hoja,
// 4 cinta (estelas Trails: u a lo largo, v a lo ancho), 5 llama (lengua con ruido que se erosiona al envejecer: el alfa
// del color a lo largo de la vida es la edad), 6 humo (bocanada irregular blanda), 7 rizo de aire (arco en C que gira),
// 8 mota de luz (luz24: nucleo calido, halo suave y destello de cuatro puntas; con _AgeStreams cada mota parpadea a su ritmo).
// Rama por uniforme: un solo shader para todos los looks.
// _UseTex = 1: la forma sale de _MainTex (arte pintado, blanco/gris sobre negro o transparente) en vez de la forma procedural;
// si es un flipbook, _FlipbookTiles = (columnas, filas) y ElementVfx.ConfigureFlipbook arma el Texture Sheet Animation.
// _TexAlpha = 1: la silueta es el alfa de la imagen (fondo transparente) y el gris solo sombrea; 0: la luminancia (fondo negro).
// _VerticalTint = 1: el color sale del material y del gradiente del look solo se usa el alfa (fuego anime): el gris oscuro del
// dibujo es el borde (_EdgeColor), el medio el cuerpo (_BaseColor), lo blanco el nucleo (_RimColor), y arriba de cada cuadro
// se vira a rojo vivo (_TopColor). _AlphaCut recorta el halo suave para un borde nitido. Con textura, el modo alfa tambien
// multiplica por _Intensity (>1 = brilla con el bloom).
Shader "SpellSimulator/SpellParticle"
{
    Properties
    {
        [Toggle] _UseTex ("Use Texture", Float) = 0
        _MainTex ("Texture / Flipbook", 2D) = "white" {}
        _FlipbookTiles ("Flipbook Tiles (cols, rows)", Vector) = (1, 1, 0, 0)
        [Toggle] _TexAlpha ("Silhouette From Alpha", Float) = 0
        [Toggle] _VerticalTint ("Vertical Tint (material colors)", Float) = 0
        _BaseColor ("Body Color", Color) = (1, 0.82, 0.3, 1)
        _EdgeColor ("Edge Color (dark relief)", Color) = (1, 0.5, 0.1, 1)
        _TopColor ("Top Color (tips)", Color) = (1, 0.22, 0.06, 1)
        _TopStart ("Top Start (0-1 of frame)", Range(0, 1)) = 0.6
        _AlphaCut ("Alpha Cut (sharp edge)", Range(0, 0.9)) = 0
        _MaskGain ("Mask Gain (fondo negro: gris -> solido)", Range(1, 4)) = 1
        [Toggle] _FrameBlend ("Flipbook Frame Blending", Float) = 0
        _TexWobble ("Texture Wobble", Range(0, 0.1)) = 0
        _NoiseErode ("Noise Dissolve with age (needs _AgeStreams)", Range(0, 2)) = 0
        _LumShade ("Shade by gray of the art", Range(0, 1)) = 0
        [Toggle] _AgeStreams ("Age/Random streams (atlases, not trails)", Float) = 0
        [Toggle] _UVSwap ("Swap UV (vertical flow texture on a ribbon)", Float) = 0
        _UVScroll ("UV Scroll (x, y per second)", Vector) = (0, 0, 0, 0)
        [Toggle] _Additive ("Additive", Float) = 1
        _Softness ("Softness", Range(0.01, 1)) = 0.6
        _Intensity ("Intensity", Range(0, 8)) = 1.5
        _Shape ("Shape", Float) = 0
        _RimColor ("Rim Color", Color) = (1, 1, 1, 1)
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend [_SrcBlend] [_DstBlend]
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
                float _Additive;
                float _Softness;
                float _Intensity;
                float _Shape;
                float4 _RimColor;
                float _UseTex;
                float4 _FlipbookTiles;
                float4 _MainTex_ST;
                float _TexAlpha;
                float _VerticalTint;
                float4 _BaseColor;
                float4 _EdgeColor;
                float4 _TopColor;
                float _TopStart;
                float _AlphaCut;
                float _MaskGain;
                float _FrameBlend;
                float _TexWobble;
                float _NoiseErode;
                float _LumShade;
                float _AgeStreams;
                float _UVSwap;
                float4 _UVScroll;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                // xy = uv del cuadro; zw = uv del cuadro siguiente y blend = mezcla (Custom Vertex Streams UV2 + AnimBlend,
                // solo si _FrameBlend; sin esos streams zw/blend quedan en 0 y no se usan).
                float4 uv : TEXCOORD0;
                float blend : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                float blend : TEXCOORD1;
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

            float Fbm(float2 q)
            {
                return VNoise(q) * 0.6 + VNoise(q * 2.07 + 5.3) * 0.4;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                output.blend = input.blend;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 uv0 = input.uv.xy;
                float2 p = uv0 * 2.0 - 1.0;
                float d = length(p);
                float mask = saturate((1.0 - d) / _Softness);
                mask *= mask;
                float4 c = input.color;
                if (_UseTex > 0.5)
                {
                    // Arte pintado: la luminancia (fondo negro) o el alfa (fondo transparente) da la forma; el color lo pone
                    // el gradiente del look. Las zonas mas claras se calientan hacia _RimColor (nucleo brillante).
                    float2 tiles = max(_FlipbookTiles.xy, float2(1.0, 1.0));
                    float2 off = 0;
                    if (_TexWobble > 0.0)
                    {
                        // Ondulacion suave dentro del cuadro (mas arriba que abajo): el dibujo "respira" entre cuadros.
                        float2 local = frac(uv0 * tiles);
                        float w = Fbm(local * 3.0 + float2(0.0, -_Time.y * 1.6));
                        float w2 = Fbm(local * 3.0 + float2(4.1, -_Time.y * 1.3));
                        off = float2(w - 0.5, (w2 - 0.5) * 0.5) * _TexWobble * local.y / tiles;
                    }
                    // Texturas de flujo (chorro): se puede girar el UV y hacerlo correr a lo largo de la cinta.
                    float2 suv = (_UVSwap > 0.5 ? uv0.yx : uv0) + _UVScroll.xy * _Time.y;
                    float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, suv + off);
                    if (_FrameBlend > 0.5)
                        t = lerp(t, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv.zw + off), saturate(input.blend));
                    float lum = max(t.r, max(t.g, t.b));
                    mask = _TexAlpha > 0.5 ? t.a : saturate(lum * _MaskGain) * t.a;
                    mask = saturate((mask - _AlphaCut) / max(1.0 - _AlphaCut, 0.001));
                    if (_AgeStreams > 0.5 && _NoiseErode > 0.0)
                    {
                        // Disolucion con ruido al envejecer (uv.z = azar estable, uv.w = edad): se deshace en jirones, no se apaga parejo.
                        float2 cell = frac(uv0 * tiles);
                        float rn = Fbm(cell * 3.2 + input.uv.z * 17.0 + float2(0.0, -_Time.y * 0.9));
                        float ag = saturate(input.uv.w);
                        mask = smoothstep(0.0, 0.18, mask - ag * ag * _NoiseErode - (1.0 - rn) * 0.6 * ag * _NoiseErode);
                    }
                    if (_VerticalTint > 0.5)
                    {
                        // Rampa por el gris del dibujo: borde naranja -> cuerpo amarillo -> nucleo casi blanco.
                        float3 col = lerp(_EdgeColor.rgb, _BaseColor.rgb, smoothstep(0.35, 0.75, lum));
                        col = lerp(col, _RimColor.rgb, smoothstep(0.86, 1.0, lum));
                        // Altura dentro del cuadro del flipbook (0 abajo, 1 arriba): rojo vivo solo en las puntas (no en el nucleo).
                        float v = frac(uv0.y * tiles.y);
                        col = lerp(col, _TopColor.rgb, smoothstep(_TopStart, 1.0, v) * (1.0 - smoothstep(0.86, 1.0, lum)));
                        c.rgb = col;
                    }
                    else
                    {
                        c.rgb = lerp(c.rgb, _RimColor.rgb, smoothstep(0.8, 1.0, lum) * 0.6);
                        c.rgb *= lerp(1.0 - _LumShade, 1.0, lum); // el gris del dibujo sombrea (nervaduras, pliegues)
                    }
                }
                else if (_Shape > 0.5)
                {
                    if (_Shape < 1.5)
                    {
                        // Gota: cuerpo translucido, borde claro (espuma) y un brillo arriba a la izquierda.
                        mask = saturate((1.0 - d) / 0.12);
                        float rim = smoothstep(0.55, 0.9, d);
                        float spot = 1.0 - smoothstep(0.0, 0.28, length(p - float2(-0.3, 0.3)));
                        c.rgb = lerp(c.rgb, _RimColor.rgb, saturate(rim * 0.55 + spot));
                        c.a *= 0.55 + 0.45 * saturate(rim + spot);
                    }
                    else if (_Shape < 2.5)
                    {
                        // Bocanada toon: borde nitido, luz arriba, sombra abajo y un filo claro.
                        float edge = 0.82 + 0.04 * sin(atan2(p.y, p.x) * 6.0);
                        mask = saturate((edge - d) / 0.08);
                        float top = saturate(p.y * 0.5 + 0.5);
                        c.rgb *= 0.78 + 0.35 * top;
                        c.rgb = lerp(c.rgb, _RimColor.rgb, smoothstep(edge - 0.16, edge - 0.04, d) * 0.45 * top);
                    }
                    else if (_Shape < 3.5)
                    {
                        // Hoja: lente con punta, nervio central mas oscuro.
                        float w = 0.48 * (1.0 - p.y * p.y);
                        mask = saturate((w - abs(p.x)) / 0.06);
                        c.rgb *= 1.0 - 0.3 * (1.0 - smoothstep(0.0, 0.06, abs(p.x)));
                    }
                    else if (_Shape < 4.5)
                    {
                        // Cinta de estela: centro brillante, se afina hacia la cola.
                        float across = abs(uv0.y * 2.0 - 1.0);
                        float along = smoothstep(0.0, 0.12, uv0.x) * (1.0 - uv0.x);
                        mask = saturate((1.0 - across) / 0.5) * along;
                        c.rgb = lerp(c.rgb, _RimColor.rgb, saturate(1.0 - across * 2.5));
                    }
                    else if (_Shape < 5.5)
                    {
                        // Llama: gota alargada hacia arriba con bordes de ruido que suben; al envejecer (alfa baja) se erosiona
                        // en jirones. Nucleo caliente (_RimColor) en el centro, color del gradiente en los bordes.
                        float2 q = float2(p.x * (1.0 + 0.55 * (p.y * 0.5 + 0.5)), p.y * 0.85 - 0.1);
                        float body = 1.0 - length(q);
                        float n = Fbm(p * 2.4 + float2(0.0, -_Time.y * 2.6));
                        float age = 1.0 - saturate(input.color.a);
                        mask = smoothstep(0.0, 0.32, body + (n - 0.5) * 0.9 - age * 0.55);
                        float heat = saturate(body * 1.3 + (n - 0.5) * 0.3 - age * 0.6);
                        c.rgb = lerp(c.rgb, _RimColor.rgb, heat * heat);
                        c.a = saturate(c.a * 1.4);
                    }
                    else if (_Shape < 6.5)
                    {
                        // Humo: bocanada irregular blanda, mas densa abajo y deshilachada arriba.
                        float n = Fbm(p * 2.0 + float2(3.7, -_Time.y * 0.6));
                        float body = 1.0 - d * (0.85 + 0.3 * n);
                        mask = smoothstep(0.0, 0.55, body + (n - 0.5) * 0.5);
                        c.rgb *= 0.82 + 0.3 * saturate(p.y * 0.5 + 0.5) * n;
                    }
                    else if (_Shape < 7.5)
                    {
                        // Rizo de aire: arco en C de trazo que se afina en las puntas; con giro y alfa baja se ven remolinos.
                        float ang = atan2(p.y, p.x);
                        float ring = 1.0 - abs(d - 0.62) / 0.17;
                        float gap = smoothstep(-0.2, 1.1, cos(ang - 0.6));
                        mask = saturate(ring * 1.4) * gap;
                        mask *= mask;
                        c.rgb = lerp(c.rgb, _RimColor.rgb, saturate(ring) * 0.5);
                    }
                    else
                    {
                        // Mota de luz (luz24, estilo Witch Hat Atelier): nucleo chico casi blanco, halo ancho y tenue, y un destello en
                        // cruz que gira despacio. Todo cae a 0 antes del borde del quad (sin cuadrado visible). Con _AgeStreams (uv.z =
                        // azar estable) cada mota parpadea con su fase; sin streams, todas laten juntas pero suave.
                        float seed = _AgeStreams > 0.5 ? input.uv.z : 0.0;
                        float ang = _Time.y * 0.6 + seed * 6.2832;
                        float2 r = float2(p.x * cos(ang) - p.y * sin(ang), p.x * sin(ang) + p.y * cos(ang));
                        float2 a = abs(r);
                        float core = exp(-d * d * 30.0);
                        float halo = exp(-d * d * 5.0) * 0.45;
                        float star = (exp(-a.x * 26.0) * exp(-a.y * 3.6) + exp(-a.y * 26.0) * exp(-a.x * 3.6)) * 0.4;
                        float twinkle = 0.62 + 0.38 * sin(_Time.y * (7.0 + seed * 5.0) + seed * 40.0);
                        mask = saturate(core + (halo + star * twinkle) * (0.75 + 0.25 * twinkle)) * saturate((1.0 - d) / 0.2);
                        c.rgb = lerp(c.rgb, _RimColor.rgb, saturate(core * 1.3));
                    }
                }
                if (_Additive > 0.5)
                    return float4(c.rgb * c.a * mask * _Intensity, 1);
                if (_UseTex > 0.5)
                    return float4(c.rgb * _Intensity, c.a * mask);
                return float4(c.rgb, c.a * mask);
            }
            ENDHLSL
        }
    }
}
