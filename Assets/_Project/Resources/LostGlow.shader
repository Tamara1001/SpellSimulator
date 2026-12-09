// Brillo suave de la herramienta perdida y motas de su rastro (LostToolBeacon, controles22). Quad o partícula con UV 0..1: un
// disco que se desvanece hacia el borde, aditivo. _ZTest lo elige el material: Always para el brillo (se ve a través de lo que
// tape la herramienta) y LessEqual para las motas. Va en Resources/ para que entre en la build sin tocar assets de render.
Shader "SpellSimulator/LostGlow"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.86, 0.5, 1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+50" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _ZTest;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float d = length(i.uv - 0.5) * 2.0;
                half a = saturate(1.0 - d);
                a = a * a * _Color.a * i.color.a;
                return half4(_Color.rgb * i.color.rgb * a, a);
            }
            ENDHLSL
        }
    }
}
