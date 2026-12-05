// Cielo estilo anime para URP (skybox, apto Quest: 2-3 muestras por pixel). Degrade horizonte -> cenit, suelo abajo,
// sol con halo hacia la luz principal y dos franjas de nubes pintadas (tex_sky_clouds: blanco sobre negro, se repite
// de izquierda a derecha) que rodean el horizonte y se mueven lento. El gris de adentro de la nube es su sombra.
Shader "SpellSimulator/AnimeSky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.24, 0.5, 0.95, 1)
        _HorizonColor ("Horizon", Color) = (0.72, 0.87, 1, 1)
        _GroundColor ("Below horizon", Color) = (0.62, 0.72, 0.8, 1)
        _GradientPower ("Gradient power", Range(0.2, 3)) = 0.6
        _SunColor ("Sun", Color) = (1, 0.95, 0.82, 1)
        _SunSize ("Sun size", Range(0.995, 0.9999)) = 0.9985
        _SunGlow ("Sun glow", Range(0, 2)) = 0.55

        [Header(Clouds)]
        _CloudTex ("Clouds (white on black, tiles horizontally)", 2D) = "black" {}
        _CloudLight ("Cloud lit", Color) = (0.97, 0.98, 1, 1)
        _CloudShadow ("Cloud shadow", Color) = (0.7, 0.78, 0.95, 1)
        _CloudRepeat ("Repeats around the sky (near, far)", Vector) = (6, 9, 0, 0)
        _CloudBand ("Band bottom/top (near), bottom/top (far) in sky height", Vector) = (0.12, 0.62, 0.06, 0.36)
        _CloudSpeed ("Speed (near, far)", Vector) = (0.004, 0.0025, 0, 0)
        _FarCloudFade ("Far clouds blend to sky", Range(0, 1)) = 0.45
        // Por debajo del umbral del bloom: si no, el bloom blanquea todo el cielo. El disco del sol queda por encima.
        _SkyExposure ("Sky exposure", Range(0.3, 1.5)) = 0.8
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                float _GradientPower;
                half4 _SunColor;
                float _SunSize;
                float _SunGlow;
                half4 _CloudLight;
                half4 _CloudShadow;
                float4 _CloudRepeat;
                float4 _CloudBand;
                float4 _CloudSpeed;
                float _FarCloudFade;
                float _SkyExposure;
            CBUFFER_END

            TEXTURE2D(_CloudTex); SAMPLER(sampler_CloudTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            // Una franja de nubes: u da la vuelta al cielo, v sube entre bottom y top. Devuelve color (rgb) y cobertura (a).
            half4 CloudBand(float3 d, float repeat, float bottom, float top, float speed, float seed)
            {
                float u = atan2(d.z, d.x) / 6.2831853 * repeat + _Time.y * speed + seed;
                float v = (d.y - bottom) / (top - bottom);
                if (v < 0 || v > 1) return 0;
                // La imagen tiene la base de la nube abajo: v = 0 es la base.
                half lum = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, float2(u, v), 0).r;
                half cover = smoothstep(0.04, 0.3, lum);   // borde suave: respeta el difuminado pintado
                half3 col = lerp(_CloudShadow.rgb, _CloudLight.rgb, smoothstep(0.45, 0.95, lum));
                return half4(col, cover);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.dir);
                float up = saturate(d.y);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, pow(up, _GradientPower));
                sky = lerp(sky, _GroundColor.rgb, saturate(-d.y * 4));

                // Sol: disco nitido y halo suave hacia la luz principal.
                float3 sunDir = _MainLightPosition.xyz;
                float s = dot(d, sunDir);
                half disc = smoothstep(_SunSize, _SunSize + 0.0006, s);
                half glow = pow(saturate(s), 64) * _SunGlow + pow(saturate(s), 8) * _SunGlow * 0.25;
                sky += _SunColor.rgb * glow;

                // Nubes: la franja lejana primero (mas chica, mezclada con el cielo), la cercana encima.
                half4 far = CloudBand(d, _CloudRepeat.y, _CloudBand.z, _CloudBand.w, _CloudSpeed.y, 0.37);
                far.rgb = lerp(far.rgb, _HorizonColor.rgb, _FarCloudFade);
                sky = lerp(sky, far.rgb, far.a);
                half4 near = CloudBand(d, _CloudRepeat.x, _CloudBand.x, _CloudBand.y, _CloudSpeed.x, 0);
                // Las nubes del lado del sol se iluminan un poco (borde calido).
                near.rgb += _SunColor.rgb * pow(saturate(s), 6) * 0.25;
                sky = lerp(sky, near.rgb, near.a);

                sky *= _SkyExposure;
                sky = lerp(sky, _SunColor.rgb * 2.2, disc * (1 - near.a) * (1 - far.a));
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
