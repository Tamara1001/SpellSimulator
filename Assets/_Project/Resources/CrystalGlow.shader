// Cristal de los hechizos de cristal (cristales18, Tamara 2026-12-08: «celestes, hermosos y que iluminen un poquito»): la placa de piso y
// la esfera de alcance de CrystalSpell. Translucido celeste con facetas (normal plana por derivadas: cada cara brilla distinto y titila
// despacio), borde por fresnel blanco celeste, brillo interno hacia el centro y un destello del sol en las caras. Premultiplicado
// (Blend One OneMinusSrcAlpha): el cuerpo es transparente y el brillo suma luz. _Color (y su alfa, el desvanecido) llega por
// MaterialPropertyBlock desde CrystalTimedVisual: un solo material compartido, ninguno por cast (opt-vfx).
// Sin tonemapping (_GlowLdr = 1, Rendering/LdrGlow) el brillo se comprime con 1 - e^-x y nucleo caliente, como StylizedLit.
// Sin half (KI-104: WebGL), compatible con stereo instancing (Quest). En Resources para entrar al build (Shader.Find).
Shader "SpellSimulator/CrystalGlow"
{
    Properties
    {
        _Color ("Color (MPB: CrystalTimedVisual)", Color) = (0.6, 0.88, 1, 0.9)
        _RimColor ("Borde y brillo", Color) = (0.78, 0.96, 1, 1)
        _Glow ("Brillo interno", Range(0, 2)) = 0.7
        _Rim ("Borde (fresnel)", Range(0, 3)) = 1.3
        _Sparkle ("Destello del sol", Range(0, 2)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Crystal"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off   // la esfera de alcance se ve tambien desde adentro (el jugador suele estar dentro)

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _RimColor;
                float _Glow;
                float _Rim;
                float _Sparkle;
            CBUFFER_END

            float _GlowLdr;   // global de LdrGlow

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 v = GetWorldSpaceNormalizeViewDir(input.positionWS);
                // Faceta: normal plana de la cara (derivadas), del lado de la normal de la malla.
                float3 facetN = normalize(cross(ddy(input.positionWS), ddx(input.positionWS)));
                if (dot(facetN, input.normalWS) < 0.0) facetN = -facetN;
                float ndv = saturate(abs(dot(facetN, v)));
                float fres = pow(1.0 - ndv, 3.0);
                float inner = ndv * ndv;

                // Cada cara con su brillo propio (hash de la normal) que titila despacio.
                float facet = frac(sin(dot(round(facetN * 6.0), float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float shimmer = 0.8 + 0.2 * sin(_Time.y * 1.7 + facet * 6.2832);

                Light sun = GetMainLight();
                float spec = pow(saturate(dot(reflect(-v, facetN), sun.direction)), 24.0) * _Sparkle;

                float fade = _Color.a;
                float alpha = saturate(fade * (0.4 + 0.6 * fres));
                float3 body = _Color.rgb * (0.55 + 0.45 * facet * shimmer);
                float3 glow = _RimColor.rgb * (fres * _Rim + inner * _Glow * 0.35 * shimmer) + sun.color * spec;
                glow *= fade;

                // Sin tonemapping: comprimido y con nucleo caliente (LdrGlowMath), solo el brillo.
                float3 squeezed = 1.0 - exp(-max(glow, 0.0));
                float peak = max(squeezed.r, max(squeezed.g, squeezed.b));
                squeezed = lerp(squeezed, peak.xxx, 0.45 * peak);
                glow = lerp(glow, squeezed, _GlowLdr);

                return float4(body * alpha + glow, alpha);
            }
            ENDHLSL
        }
    }
}
