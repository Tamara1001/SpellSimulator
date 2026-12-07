Shader "Hidden/SpellSimulator/UnderwaterTint"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Zero SrcColor
        ColorMask RGB

        Pass
        {
            Name "Underwater Tint"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float3 _WaterBoundsMin;
            float3 _WaterBoundsMax;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.positionCS.xy / _ScaledScreenParams.xy;
                float rawDepth = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                    clip(rawDepth - 0.00001);
                    float deviceDepth = rawDepth;
                #else
                    clip(0.99999 - rawDepth);
                    float deviceDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
                #endif

                float3 world = ComputeWorldSpacePosition(uv, deviceDepth, UNITY_MATRIX_I_VP);
                float3 interior = min(world - _WaterBoundsMin, _WaterBoundsMax - world);
                clip(min(interior.x, min(interior.y, interior.z)));

                // Una transición corta justo en la línea del agua evita un borde duro.
                float belowSurface = _WaterBoundsMax.y - world.y;
                float edge = smoothstep(0.0, 0.025, belowSurface);
                float distanceInWater = LinearEyeDepth(rawDepth, _ZBufferParams);
                half strength = edge * lerp(0.65, 1.0, saturate(distanceInWater / 5.0));
                half3 tint = lerp(half3(1.0, 1.0, 1.0), half3(0.38, 0.73, 1.0), strength);

                // Causticas y vaiven de luz (solo PC; Docs/AGUA_BAJO_AGUA_PROPUESTA.md): lineas claras que se mueven sobre lo sumergido,
                // mas debiles con la profundidad y la distancia. El multiplicado puede pasar de 1 (destino HDR): aclara.
                float t = _Time.y;
                float2 q = world.xz * 0.85 + float2(world.y * 0.3, 0.0);
                float a = q.x * 2.1 + sin(q.y * 1.7 + t * 0.9) * 1.3 + t * 0.55;
                float b = q.y * 2.3 + sin(q.x * 1.5 - t * 0.7) * 1.4 - t * 0.45;
                float caustic = pow(saturate(1.0 - abs(sin(a) * sin(b)) * 1.6), 6.0);
                half fade = edge * saturate(1.0 - belowSurface / 6.0) * saturate(1.0 - distanceInWater / 25.0);
                half sway = 1.0 + 0.035 * sin(t * 1.6 + world.y * 2.0 + world.x * 0.4);
                tint *= sway * (1.0 + 0.45 * caustic * fade);
                return half4(tint, 1.0);
            }
            ENDHLSL
        }
    }
}
