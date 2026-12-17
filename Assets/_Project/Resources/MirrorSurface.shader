// Luna del espejo de pie WHA (W4). Muestra el reflejo que dibuja PlanarMirror en _MirrorTexL/_MirrorTexR (uno por ojo en VR)
// leyendo la textura con la uv de la luna: la cámara del reflejo encuadra justo la luna (tanda espejo, 2026-12-07). Con _MirrorOn = 0 (lejos, de espaldas o fuera de vista) queda el celeste pintado
// del modelo, con un degradé suave; entre los dos hay un fundido. _MirrorOn y las texturas las pone PlanarMirror por
// MaterialPropertyBlock. Opaco, sin half (KI-104: WebGL), compatible con stereo instancing (Quest). En Resources para entrar al build.
Shader "SpellSimulator/MirrorSurface"
{
    Properties
    {
        _BaseColor ("Color pintado (sin reflejo)", Color) = (0.70, 0.80, 0.88, 1)
        _Tint ("Tinte del reflejo", Color) = (0.93, 0.97, 1.0, 1)
        _MirrorOn ("Reflejo encendido", Range(0, 1)) = 0
        [NoScaleOffset] _MirrorTexL ("Reflejo (ojo izquierdo o único)", 2D) = "black" {}
        [NoScaleOffset] _MirrorTexR ("Reflejo (ojo derecho)", 2D) = "black" {}
        // spacewarp (KI-253): 0 = la luna no aporta vectores de movimiento (Application SpaceWarp).
        [HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Mirror"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Tint;
                float _MirrorOn;
            CBUFFER_END

            TEXTURE2D(_MirrorTexL); SAMPLER(sampler_MirrorTexL);
            TEXTURE2D(_MirrorTexR); SAMPLER(sampler_MirrorTexR);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float fog : TEXCOORD1;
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
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Pintado: celeste con un degradé de arriba (más claro) a abajo, como la luna del render de Blender.
                float3 painted = _BaseColor.rgb * lerp(0.9, 1.08, input.uv.y);

                float2 suv = input.uv;
                float3 refl;
                #if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
                    if (unity_StereoEyeIndex == 0) refl = SAMPLE_TEXTURE2D(_MirrorTexL, sampler_MirrorTexL, suv).rgb;
                    else refl = SAMPLE_TEXTURE2D(_MirrorTexR, sampler_MirrorTexR, suv).rgb;
                #else
                    refl = SAMPLE_TEXTURE2D(_MirrorTexL, sampler_MirrorTexL, suv).rgb;
                #endif
                refl *= _Tint.rgb;

                // El reflejo ya trae la niebla de su cámara: solo se la suma al color pintado.
                float3 col = lerp(MixFog(painted, input.fog), refl, saturate(_MirrorOn));
                return float4(col, 1.0);
            }
            ENDHLSL
        }

        // spacewarp (KI-253): profundidad de la luna para el cuadro sintetizado (sin esto el reflejo «nada» como si estuviera en el
        // fondo al mover la cabeza). El reflejo en sí se actualiza a medio ritmo: lo que se ve adentro no tiene vectores propios.
        Pass
        {
            Name "XRMotionVectors"
            Tags { "LightMode" = "XRMotionVectors" }
            ColorMask RGBA
            Cull Back
            Stencil { WriteMask 1 Ref 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex RigidMotionVert
            #pragma fragment RigidMotionFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Tint;
                float _MirrorOn;
            CBUFFER_END
            #include "../Materials/Include/RigidMotionVectors.hlsl"
            ENDHLSL
        }
    }
}
