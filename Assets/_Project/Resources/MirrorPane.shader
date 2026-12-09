// Luna del espejo falso (espejo18, PlanarMirror), pasos 1 y 3. Con el reflejo prendido la luna lleva tres materiales:
//   1. Marca (cola 2050): con la profundidad normal, marca el bit 64 del stencil donde la luna se ve (no pinta ni escribe z).
//   2. Borrado (cola 2051, MirrorClear.shader): donde esta la marca, pinta la niebla del espejo y lleva la z al fondo.
//      Despues (cola 2060) se dibujan las copias reflejadas del cuarto y de los avatares, solo dentro de la marca.
//   3. Sello (cola 2070): donde esta la marca, vuelve a poner la z de la luna (lo de atras de la pared no se ve por el hueco) y
//      pinta encima el velo: el color pintado con alfa (1 - _MirrorOn) mas un brillo leve del vidrio.
// Los estados (stencil, z, color, mezcla) son propiedades: el mismo shader sirve para la marca y el sello. Opaco por cola (< 2500),
// sin half (KI-104: WebGL), con stereo instancing (Quest). En Resources para entrar al build (PlanarMirror lo carga con Shader.Find).
Shader "SpellSimulator/MirrorPane"
{
    Properties
    {
        _BaseColor ("Color pintado (sin reflejo)", Color) = (0.70, 0.80, 0.88, 1)
        _Tint ("Brillo del vidrio", Color) = (0.93, 0.97, 1.0, 1)
        _GlassAlpha ("Brillo del vidrio (alfa)", Range(0, 0.3)) = 0.06
        _MirrorOn ("Reflejo encendido", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _StencilComp ("Stencil comp", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _StencilPass ("Stencil pass", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
        [Enum(Off, 0, On, 1)] _ZWrite ("ZWrite", Float) = 0
        _ColorMask ("Color mask", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Src blend", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Dst blend", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+50" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "MirrorPane"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp [_StencilComp] Pass [_StencilPass] }
            ZTest [_ZTest]
            ZWrite [_ZWrite]
            ColorMask [_ColorMask]
            Blend [_SrcBlend] [_DstBlend]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _Tint;
                float _GlassAlpha;
                float _MirrorOn;
            CBUFFER_END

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
                // El mismo celeste con degradé que MirrorSurface (la luna apagada): el fundido no salta de color.
                float3 painted = MixFog(_BaseColor.rgb * lerp(0.9, 1.08, input.uv.y), input.fog);
                float on = saturate(_MirrorOn);
                // Brillo del vidrio: una franja diagonal suave, solo con el reflejo prendido.
                float streak = smoothstep(0.18, 0.0, abs(input.uv.x + input.uv.y * 0.6 - 0.75)) * 0.6 + 0.4;
                float3 col = lerp(_Tint.rgb, painted, 1.0 - on);
                float alpha = lerp(_GlassAlpha * streak, 1.0, 1.0 - on);
                return float4(col, alpha);
            }
            ENDHLSL
        }
    }
}
