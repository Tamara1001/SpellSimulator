// impostores (KI-253): solo para el horneado (ImpostorBaker, Editor). Escribe la normal de la malla en el espacio del mundo (el modelo se
// hornea sin girar en el origen: mundo = objeto) como color 0..1, con el mismo recorte de alfa que el follaje de tarjetas. No va al juego.
Shader "Hidden/SpellSimulator/ImpostorBakeNormals"
{
    Properties
    {
        _BaseMap ("Atlas (alfa)", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "BakeNormals"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half _Cutoff;
                float _Cull;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; half alpha : TEXCOORD2; };

            Varyings vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.alpha = _Cutoff > 0.0 ? input.color.a : 1.0;   // StylizedLit guarda el id de detalle en el alfa del vértice: no es transparencia
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * input.alpha;
                clip(a - _Cutoff);
                return half4(normalize(input.normalWS) * 0.5 + 0.5, 1);
            }
            ENDHLSL
        }
    }
}
