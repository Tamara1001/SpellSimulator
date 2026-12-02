// Humo estilizado: cada particula es una bocanada pintada (una celda al azar del atlas _MainTex, blanco/gris sobre negro)
// que un ruido pintado (_NoiseTex, tileable) en movimiento va disolviendo en jirones a medida que envejece. Sombreado toon
// de dos tonos (luz arriba / sombra) a partir del gris del dibujo, tenido por el color de la particula (gradiente del look).
// Custom Vertex Streams: UV, StableRandom.x, AgePercent en TEXCOORD0.xyzw (los arma ElementVfx.ConfigureFlipbook si
// _AgeStreams = 1). Alfa normal. Barato en Quest: dos muestras de textura.
Shader "SpellSimulator/SmokePuff"
{
    Properties
    {
        _MainTex ("Puff Atlas (white on black)", 2D) = "white" {}
        _FlipbookTiles ("Atlas Tiles (cols, rows, random=1)", Vector) = (2, 2, 1, 0)
        _NoiseTex ("Dissolve Noise (tileable)", 2D) = "gray" {}
        _NoiseScale ("Noise scale", Range(0.2, 4)) = 1.3
        _NoiseSpeed ("Noise drift", Range(0, 1)) = 0.12
        _Dissolve ("Dissolve with age", Range(0, 2)) = 1.1
        _Softness ("Edge softness", Range(0.01, 0.5)) = 0.12
        _ShapeGain ("Shape gain (solid body)", Range(1, 4)) = 1.8
        _ColorLight ("Light tone", Color) = (0.92, 0.9, 0.88, 1)
        _ColorShadow ("Shadow tone", Color) = (0.48, 0.45, 0.47, 1)
        _ShadeStep ("Toon step", Range(0, 1)) = 0.5
        _Opacity ("Opacity", Range(0, 1)) = 0.85
        [HideInInspector] _UseTex ("Use Texture", Float) = 1
        [HideInInspector] _AgeStreams ("Needs age/random streams", Float) = 1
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
                float4 _MainTex_ST;
                float4 _FlipbookTiles;
                float4 _NoiseTex_ST;
                float _NoiseScale;
                float _NoiseSpeed;
                float _Dissolve;
                float _Softness;
                float _ShapeGain;
                float4 _ColorLight;
                float4 _ColorShadow;
                float _ShadeStep;
                float _Opacity;
                float _UseTex;
                float _AgeStreams;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0; // xy = uv (celda del atlas), z = random estable, w = edad 0-1
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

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
                float age = saturate(input.uv.w);

                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                float shape = max(t.r, max(t.g, t.b)) * t.a;

                // Ruido en coordenadas de la celda, desfasado por particula y subiendo despacio.
                float2 tiles = max(_FlipbookTiles.xy, float2(1.0, 1.0));
                float2 local = frac(uv * tiles);
                float2 nuv = local * _NoiseScale + float2(rnd * 0.37, rnd * 0.71) + float2(0.0, -_Time.y * _NoiseSpeed);
                float n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, nuv).r;

                // Disolucion: al envejecer el ruido come la bocanada desde lo mas fino (bordes y zonas grises).
                // La silueta es mas solida que el gris del dibujo (_ShapeGain): el sombreado no se vuelve transparente.
                float body = saturate(shape * _ShapeGain);
                float d = body - age * age * _Dissolve - (1.0 - n) * 0.35 * age * age;
                float alpha = smoothstep(0.0, _Softness, d);

                // Toon de dos tonos: lo claro del dibujo (+ un poco de ruido) es la luz, lo oscuro la sombra.
                float lit = smoothstep(_ShadeStep - 0.06, _ShadeStep + 0.06, shape + (n - 0.5) * 0.25);
                float3 col = lerp(_ColorShadow.rgb, _ColorLight.rgb, lit) * input.color.rgb;

                return float4(col, alpha * input.color.a * _Opacity);
            }
            ENDHLSL
        }
    }
}
