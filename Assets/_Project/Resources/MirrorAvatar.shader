// Avatares reflejados del espejo falso (espejo18, PlanarMirror): el clon de cada parte del cuerpo (comparte malla y huesos con
// el original) se dibuja con este shader, que lo refleja en el vertice por el plano del espejo activo (_MirrorPlane, global) y
// lo ilumina en el punto ORIGINAL: luz principal con su sombra y ambiente (SH), como el avatar real, sin la luz del sol que
// pega del otro lado de la pared. Solo dentro de la luna (stencil 64, ver MirrorPane.shader), cola 2060, fundido a la niebla
// del espejo. Lee _BaseMap/_BaseColor como URP Lit: los property blocks del aspecto (piel, ropa, cara) se copian tal cual.
// Sin half (KI-104), con stereo instancing. En Resources para el build.
Shader "SpellSimulator/MirrorAvatar"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        [Toggle] _AlphaClip ("Alpha clip", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+60" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "MirrorAvatar"
            Tags { "LightMode" = "UniversalForward" }
            // La reflexion invierte el orden de los vertices: las caras de adelante quedan en sentido antihorario.
            Cull Front
            Stencil { Ref 64 ReadMask 64 Comp Equal }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _Cutoff;
                float _AlphaClip;
            CBUFFER_END

            float4 _MirrorPlane;
            float4 _MirrorFogColor;
            float4 _MirrorFade;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;   // punto original (para la luz y la sombra)
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float depth : TEXCOORD3;          // distancia del original a la luna = profundidad del reflejo
                float fog : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float side = dot(_MirrorPlane.xyz, positionWS) + _MirrorPlane.w;
                float3 reflected = positionWS - 2.0 * side * _MirrorPlane.xyz;
                output.positionCS = TransformWorldToHClip(reflected);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.depth = side;
                output.fog = ComputeFogFactorZ0ToFar(distance(reflected, GetCameraPositionWS()));
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                if (_AlphaClip > 0.5) clip(albedo.a - _Cutoff);
                float3 n = normalize(input.normalWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float ndl = saturate(dot(n, light.direction));
                float3 col = albedo.rgb * (SampleSH(n) + light.color * ndl * light.shadowAttenuation * light.distanceAttenuation);
                col = MixFog(col, input.fog);
                col = lerp(col, _MirrorFogColor.rgb, smoothstep(_MirrorFade.x, _MirrorFade.y, input.depth));
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
