Shader "Hidden/SpellSimulator/PortalTransition"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "Portal Transition"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_PortalNoise);
            SAMPLER(sampler_PortalNoise);
            float _PortalStrength;   // 0..1 (ya multiplicada por la intensidad de plataforma)
            float _PortalPhase;      // 0..1 avance del efecto
            float _PortalDistort;    // 1 en PC, 0 en VR (sin deformar la imagen)

            // Paleta iridiscente del portal: rosa -> cian -> dorado -> lila (pastel, acorde al resto del juego).
            half3 Iridescent(float h)
            {
                h = frac(h) * 4.0;
                half3 c0 = half3(1.00, 0.55, 0.85);
                half3 c1 = half3(0.45, 0.95, 1.00);
                half3 c2 = half3(1.00, 0.86, 0.45);
                half3 c3 = half3(0.72, 0.58, 1.00);
                half3 a = h < 1.0 ? c0 : h < 2.0 ? c1 : h < 3.0 ? c2 : c3;
                half3 b = h < 1.0 ? c1 : h < 2.0 ? c2 : h < 3.0 ? c3 : c0;
                return lerp(a, b, smoothstep(0.0, 1.0, frac(h)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float s = _PortalStrength;
                float t = _Time.y;

                float aspect = _ScreenParams.x / max(_ScreenParams.y, 1.0);
                float2 c = uv - 0.5;
                float2 ca = float2(c.x * aspect, c.y);
                float r = length(ca) / (0.5 * sqrt(aspect * aspect + 1.0)); // 0 centro, 1 esquina
                float ang = atan2(ca.y, ca.x);

                // Ruido que se arrastra en espiral: desordena el remolino y el brillo.
                float2 nuv = float2(ang * 0.32 + t * 0.05, r * 1.4 - t * 0.35);
                float n = SAMPLE_TEXTURE2D(_PortalNoise, sampler_PortalNoise, nuv).r;
                float n2 = SAMPLE_TEXTURE2D(_PortalNoise, sampler_PortalNoise, uv * 1.7 + float2(t * 0.07, -t * 0.04)).r;

                // Mascara de borde: el centro queda limpio.
                float edge = smoothstep(0.35, 1.0, r + (n - 0.5) * 0.25) * s;

                // --- Distorsion (solo PC): remolino de los bordes + empuje con ruido + aberracion cromatica.
                float d = edge * _PortalDistort;
                float swirl = d * (0.55 + 0.35 * sin(t * 2.3)) * (1.0 - _PortalPhase * 0.5);
                float sn, cs;
                sincos(swirl, sn, cs);
                float2 rc = float2(c.x * cs - c.y * sn, c.x * sn + c.y * cs);
                rc += (float2(n, n2) - 0.5) * 0.045 * d;
                rc *= 1.0 - 0.06 * d; // leve zoom hacia adentro en los bordes
                float2 duv = rc + 0.5;
                float2 dir = normalize(c + 1e-5) * 0.018 * d;

                half3 col;
                col.r = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, duv + dir).r;
                col.g = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, duv).g;
                col.b = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, duv - dir).b;

                // --- Color iridiscente en los bordes (PC y VR).
                half3 irid = Iridescent(ang / 6.2831853 + t * 0.18 + n * 0.6);
                float glow = edge * (0.45 + 0.55 * n2);
                // Aro que entra desde los bordes y se apaga al llegar.
                float ringR = lerp(1.05, 0.45, _PortalPhase);
                float ring = exp(-pow((r - ringR + (n - 0.5) * 0.08) / 0.07, 2.0)) * s * (1.0 - _PortalPhase) * _PortalDistort;

                // Mezcla tipo "screen": aclara con color sin quemar la imagen.
                half3 add = irid * saturate(glow * 0.75 + ring * 0.9);
                col = 1.0 - (1.0 - col) * (1.0 - add);
                // Vineteado tenido muy suave (es todo lo que queda en VR).
                col = lerp(col, col * lerp(1.0, 0.75, edge) + irid * 0.12 * edge, edge * 0.6);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
