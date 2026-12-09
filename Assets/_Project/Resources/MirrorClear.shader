// Luna del espejo falso (espejo18, PlanarMirror), paso 2 (ver MirrorPane.shader): donde la marca dejo el bit 64 del stencil,
// pinta la niebla del espejo (_MirrorFogColor, global) y lleva la profundidad al fondo, para que las copias reflejadas que van
// detras de la luna (y detras de la pared real) se dibujen. Sin half (KI-104), con stereo instancing. En Resources para el build.
Shader "SpellSimulator/MirrorClear"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+51" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "MirrorClear"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            Stencil { Ref 64 ReadMask 64 Comp Equal }
            ZTest Always
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _MirrorFogColor;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            float4 frag(Varyings input, out float depth : SV_Depth) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                #if UNITY_REVERSED_Z
                depth = 0.0;
                #else
                depth = 1.0;
                #endif
                return float4(_MirrorFogColor.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
