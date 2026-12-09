// Vidrio de los faroles (luz24, Tamara: «más natural y transparente… un círculo de cristal que se llena de luz adentro»). Va en la
// submalla de vidrio que arma LowPolyMesh.BeginGlass (WhaProps.CocoLanternInto / CocoGlassInto) y lo asigna LanternGlassSetup al
// final del Build. Transparente y premultiplicado (Blend One OneMinusSrcAlpha, sin ZWrite):
//  - borde: fresnel verdoso y el reflejo del cielo/sonda (reflexion especular barata) mas un brillo de la luz principal;
//  - adentro: la luz del farol (color HDR por vertice) llena la esfera, mas fuerte en el centro visto y suave hacia el borde, como un
//    volumen; no es un disco opaco. El color por vertice oscuro (farol apagado) deja solo el vidrio.
// La normal suave sale del canal tangent (xyz; LowPolyMesh guarda ahi la normal suavizada del contorno), asi la esfera low-poly se
// ve redonda. _Fill escala la luz de adentro (MaterialPropertyBlock: TutorialLampGlow la hace crecer al encenderse).
Shader "SpellSimulator/LanternGlass"
{
    Properties
    {
        _GlassColor ("Glass Tint", Color) = (0.62, 0.9, 0.74, 1)
        _RimPower ("Fresnel Power", Range(1, 8)) = 3
        _RimAlpha ("Fresnel Opacity", Range(0, 1)) = 0.55
        _BaseAlpha ("Base Opacity", Range(0, 0.5)) = 0.08
        _Reflect ("Reflection", Range(0, 2)) = 0.8
        _Highlight ("Highlight", Range(0, 4)) = 1.4
        _Fill ("Inner Light", Range(0, 2)) = 1
        _Core ("Core Sharpness", Range(0.5, 6)) = 1.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Glass"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlassColor;
                half _RimPower, _RimAlpha, _BaseAlpha, _Reflect, _Highlight, _Fill, _Core;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Normal suave del contorno (tangent.w = 2) si la trae; si no, la plana.
                float3 n = i.tangentOS.w > 1.5 ? i.tangentOS.xyz : i.normalOS;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(n);
                o.color = i.color;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                half ndv = saturate(dot(n, v));
                half rim = pow(1.0h - ndv, _RimPower);

                // Vidrio: tinte verdoso en el borde, reflejo del entorno y un brillo chico de la luz principal.
                float3 r = reflect(-v, n);
                half3 env = GlossyEnvironmentReflection(r, 0.15h, 1.0h);
                Light sun = GetMainLight();
                half spec = pow(saturate(dot(r, sun.direction)), 96.0h) * _Highlight;
                half3 glass = _GlassColor.rgb * (0.25h + rim) * 0.6h + env * rim * _Reflect + sun.color * spec;
                half alpha = saturate(_BaseAlpha + rim * _RimAlpha + spec * 0.5h);

                // Luz de adentro: volumen que llena la esfera (mas denso en el centro visto, sin borde duro). Se suma (aditivo).
                half3 light = i.color.rgb * _Fill;
                half core = pow(ndv, _Core);
                half3 inner = light * (core * 0.9h + 0.12h) * (1.0h - rim * 0.6h);
                inner += light * rim * 0.12h;   // el borde del vidrio toma un poco el color de la luz

                return half4(glass * alpha + inner, alpha);
            }
            ENDHLSL
        }
    }
}
