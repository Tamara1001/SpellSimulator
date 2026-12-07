// Superficie del agua vista desde abajo (UnderwaterView, Docs/AGUA_BAJO_AGUA_PROPUESTA.md): celeste brillante con un vaiven suave de luz.
// Solo se dibuja la cara de atras (Cull Front) y solo mientras la camara esta sumergida. Barato: sin texturas ni luces. Apto VR (instancing estereo).
Shader "SpellSimulator/WaterUnderside"
{
    Properties
    {
        _Color ("Color", Color) = (0.55, 0.86, 1.0, 0.6)
        _Shine ("Brillo", Float) = 1.35
        _Wave ("Vaiven de luz", Range(0, 1)) = 0.18
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Underside"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Shine;
                half _Wave;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fog : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float t = _Time.y;
                float2 p = input.positionWS.xz;
                half w = sin(p.x * 1.7 + t * 1.3) * sin(p.y * 1.3 - t * 1.1) + 0.5 * sin((p.x + p.y) * 3.1 + t * 2.0);
                half3 c = _Color.rgb * _Shine * (1.0 + _Wave * w);
                // La niebla de bajo el agua tambien la cubre: de lejos se funde con el azul.
                c = MixFog(c, input.fog);
                return half4(c, _Color.a);
            }
            ENDHLSL
        }
    }
}
