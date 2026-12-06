Shader "Hidden/SpellSimulator/BloomAdaptationLuminance"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZTest Always
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment MeasureLuminance
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float MeasureLuminance(Varyings input) : SV_Target
            {
                // Muestreo disperso de la imagen HDR. Se limita el aporte de cada punto para
                // que una emisión muy brillante y pequeña no domine toda la medición.
                float sum = 0.0;
                [unroll]
                for (int y = 0; y < 6; y++)
                {
                    [unroll]
                    for (int x = 0; x < 8; x++)
                    {
                        float2 uv = (float2(x, y) + 0.5) / float2(8.0, 6.0);
                        uv = uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
                        float3 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
                        sum += saturate(dot(color, float3(0.2126, 0.7152, 0.0722)));
                    }
                }
                return sum / 48.0;
            }
            ENDHLSL
        }
    }
}
