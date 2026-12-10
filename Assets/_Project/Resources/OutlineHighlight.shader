// Contorno fino de objetos "resaltados" (OutlineHighlight, AimOutline, InteractHint): casco invertido (caras traseras extruidas,
// ancho en metros de mundo). Va en Resources/ para que entre en la build sin tocar assets de render.
//
// apuntado17: antes se extruia por la normal del vertice. En las mallas low-poly de normales planas (cajas, libros, herramientas)
// cada cara tiene sus propios vertices, asi que al empujarlas por su normal las caras se separaban: el casco quedaba hecho tiras
// sueltas con huecos en las esquinas (las «lineas raras» de la prueba de la build 15; en una caja de 0,5 m el contorno de
// apuntado empuja 2 cm). Ahora la direccion depende solo de la posicion del vertice, asi que los vertices que comparten posicion
// se mueven igual y el casco queda cerrado:
// 1) Con la caja local de la malla (_HullCenter/_HullExtent, que pone OutlineHighlight.SetHullBounds por MaterialPropertyBlock):
//    la posicion relativa al centro dividida por la media caja, llevada al mundo con la ROTACION del objeto (sin su escala). Es la
//    «normal suavizada» de una caja: en las esquinas de un libro, un lapiz o una caja escalada empuja lo mismo en sus tres ejes, y
//    sirve igual girado. Abarca la malla entera: una caja de tablas tiene UN borde, no uno por tabla (por eso no se usa la normal
//    suavizada de LowPolyMesh en tangent, que es por pieza).
// 2) Sin esos datos: la caja del renderer en el mundo (unity_RendererBounds).
// 3) Si tampoco hay caja: radial desde el origen del objeto.
// Ojo: no prender enableInstancing en estos materiales (UnityPerDraw no se instancia: dos cascos de un mismo lote compartirian la
// caja). multi_compile_instancing queda por el estereo de un solo pase del visor. Revisado con audit-render (2026-12-08).
Shader "SpellSimulator/OutlineHighlight"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.78, 0.45, 1)
        _Width ("Ancho (m)", Float) = 0.004
        [HideInInspector] _HullCenter ("Centro local de la malla", Vector) = (0, 0, 0, 0)
        [HideInInspector] _HullExtent ("Media caja local de la malla", Vector) = (0, 0, 0, 0)
        // contorno23: Front (1) para mallas cerradas; Off (0) para mallas planas de una cara (Quad de los lienzos), que no tienen
        // caras de atras propias. Lo elige OutlineHighlight.HullMaterial segun la malla (AimOutlineMath.IsFlat).
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Caras que no se dibujan", Float) = 1
        // contorno26: 1 en el gemelo de las mallas planas (lo pone OutlineHighlight.HullMaterial). El casco de una hoja queda en el
        // MISMO plano que la hoja y el Offset solo lo corre un pelo: en PC, dibujando sobre un papel del tutorial, el dorado a veces
        // ganaba el empate y tapaba la tinta. Con esto el casco no pinta NADA adentro de la malla original: solo queda el borde que
        // sobresale (AimOutlineMath.ClipsFace es la misma regla en C#, con test).
        [HideInInspector] _ClipFace ("Recortar la cara (mallas planas)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Hull"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual
            // contorno23: el casco de una hoja (Quad) queda en el MISMO plano que la hoja. Sin esto, visto desde el lado de atras
            // ganaba el empate de profundidad y pintaba toda la hoja de dorado (relleno teñido, tinta tapada, z-fighting). Corrido
            // apenas hacia atras, la hoja siempre gana adentro y del casco solo queda el borde que sobresale.
            Offset 1, 1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width;
                float4 _HullCenter;
                float4 _HullExtent;
                float _ClipFace;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            // faceOS (contorno26): donde cae el pixel del casco en el espacio local de la malla, relativo a su centro.
            struct Varyings { float4 positionCS : SV_POSITION; float3 faceOS : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(i.positionOS.xyz);
                float3 nWS = normalize(TransformObjectToWorldNormal(i.normalOS));
                float3 q;
                if (max(_HullExtent.x, max(_HullExtent.y, _HullExtent.z)) > 1e-5)
                {
                    // 1) Caja local de la malla, girada al mundo con los ejes del objeto normalizados (sin escala).
                    float3 qOS = (i.positionOS.xyz - _HullCenter.xyz) / max(_HullExtent.xyz, 1e-5);
                    float3x3 m = (float3x3)GetObjectToWorldMatrix();
                    q = qOS.x * SafeNormalize(m._m00_m10_m20) + qOS.y * SafeNormalize(m._m01_m11_m21) + qOS.z * SafeNormalize(m._m02_m12_m22);
                }
                else
                {
                    float3 boundsMin = unity_RendererBounds_Min.xyz;
                    float3 boundsMax = unity_RendererBounds_Max.xyz;
                    float3 halfSize = (boundsMax - boundsMin) * 0.5;
                    if (max(halfSize.x, max(halfSize.y, halfSize.z)) > 1e-4)
                        q = (posWS - (boundsMin + boundsMax) * 0.5) / max(halfSize, 1e-4);   // 2) caja del renderer
                    else
                        q = posWS - TransformObjectToWorld(float3(0.0, 0.0, 0.0));           // 3) radial desde el origen
                }
                float len2 = dot(q, q);
                // Un vertice justo en el centro no tiene "afuera": ahi se usa la normal (un solo punto, no abre grietas).
                float3 dir = len2 > 1e-10 ? q * rsqrt(len2) : nWS;
                float3 offsetWS = dir * _Width;
                o.positionCS = TransformWorldToHClip(posWS + offsetWS);
                o.faceOS = i.positionOS.xyz + mul((float3x3)GetWorldToObjectMatrix(), offsetWS) - _HullCenter.xyz;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // contorno26 (= AimOutlineMath.ClipsFace): en mallas planas el casco no pinta adentro de la malla original, donde
                // esta la tinta. El eje sin espesor (el de la normal de la hoja) no cuenta; sin caja no se recorta nada.
                if (_ClipFace > 0.5)
                {
                    float3 e = _HullExtent.xyz;
                    float3 f = abs(i.faceOS);
                    // Por eje y sin operadores logicos sobre vectores (FXC y DXC los tratan distinto).
                    bool inX = e.x <= 1e-5 ? true : f.x < e.x;
                    bool inY = e.y <= 1e-5 ? true : f.y < e.y;
                    bool inZ = e.z <= 1e-5 ? true : f.z < e.z;
                    if (max(e.x, max(e.y, e.z)) > 1e-5 && inX && inY && inZ) discard;
                }
                return half4(_Color.rgb, 1);
            }
            ENDHLSL
        }
    }
}
