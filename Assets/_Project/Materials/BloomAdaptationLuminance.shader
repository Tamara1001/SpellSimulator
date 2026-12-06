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

            float _BloomHighlightWeight;
            float _BloomCenterWeight;

            float LuminanceAt(float2 uv)
            {
                uv = uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
                float3 color = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
                return max(0.0, dot(color, float3(0.2126, 0.7152, 0.0722)));
            }

            float MeasureLuminance(Varyings input) : SV_Target
            {
                // La media cuadrática da más peso a la luz distribuida sin dejar que un punto HDR domine.
                float sum = 0.0;
                float squares = 0.0;
                [unroll]
                for (int y = 0; y < 6; y++)
                {
                    [unroll]
                    for (int x = 0; x < 8; x++)
                    {
                        float luminance = saturate(LuminanceAt((float2(x, y) + 0.5) / float2(8.0, 6.0)));
                        sum += luminance;
                        squares += luminance * luminance;
                    }
                }
                float ambient = lerp(sum / 48.0, sqrt(squares / 48.0), _BloomHighlightWeight);

                // Una cuadrícula concentrada en la mirada conserva el brillo de fuentes pequeñas como el sol.
                float focused = 0.0;
                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 uv = 0.5 + float2(x, y) * float2(0.018, 0.032);
                        focused += min(LuminanceAt(uv), 2.0);
                    }
                }

                return max(ambient, focused / 9.0 * _BloomCenterWeight);
            }
            ENDHLSL
        }
    }
}
