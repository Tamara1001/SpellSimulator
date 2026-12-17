// spacewarp (KI-253): pase «XRMotionVectors» de StylizedLit (vectores de movimiento + profundidad para Application SpaceWarp).
// Se incluye DENTRO del Pass "XRMotionVectors" de StylizedLit.shader, después de su HLSLINCLUDE (usa ApplyClothOS, ApplyAmbientSway,
// _OutlineWidth, _OutlineFadeDist, _InkFadeOverride, _InkOutlineOff y _MirrorCopy de ahí). Bloque a pegar: Logs/tanda/spacewarp.md.
//
// Deformaciones: el flameo de tela y el vaivén del pasto se aplican igual al cuadro actual y al anterior (mismo reloj del viento): la
// profundidad sale exacta y el movimiento es el del objeto y la cámara; el vaivén en sí (lento, centímetros) queda a medio ritmo.
//
// Contorno de tinta (pase InkOutline, casco invertido): no tiene pase propio de movimiento (un material tiene un solo pase por LightMode).
// En su lugar ESTE pase dibuja la malla ENSANCHADA en pantalla lo mismo que el casco (misma cuenta que InkVert, con la normal suavizada):
// el borde de tinta que sobresale de la silueta toma el movimiento y la profundidad de su objeto. Sin esto, esa franja (1-3 px) tomaría el
// movimiento del fondo y en lo que se mueve rápido (manos, herramienta, Brushbuddy) la línea quedaría atrás medio cuadro: una estela de tinta.
// Profundidad: el ensanche es solo en xy de clip, la z es la de la superficie (error del orden del grosor de la línea).
// Las copias del espejo (_MirrorCopy = 1) no escriben: quedan detrás de la luna y taparían su profundidad.
#ifndef SPELLSIM_STYLIZED_MOTION_VECTORS_INCLUDED
#define SPELLSIM_STYLIZED_MOTION_VECTORS_INCLUDED

#include "SpaceWarpMotion.hlsl"

struct StylizedMotionAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 tangentOS : TANGENT;
    float3 positionOld : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct StylizedMotionVaryings
{
    float4 positionCS : SV_POSITION;
    float4 currentCS : TEXCOORD0;
    float4 prevCS : TEXCOORD1;
    UNITY_VERTEX_OUTPUT_STEREO
};

StylizedMotionVaryings StylizedMotionVert(StylizedMotionAttributes input)
{
    StylizedMotionVaryings output = (StylizedMotionVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

    float3 positionWS = ApplyAmbientSway(TransformObjectToWorld(ApplyClothOS(input.positionOS.xyz)));
    float3 prevOS = SpaceWarpPrevPositionOS(input.positionOS.xyz, input.positionOld);
    float3 prevWS = ApplyAmbientSway(SpaceWarpPrevObjectToWorld(ApplyClothOS(prevOS)));
    float4 currentCS = SpaceWarpCurrentCS(positionWS);
    float4 prevCS = SpaceWarpPrevCS(prevWS);

    // Ensanche de la tinta (= InkVert): px a 1080 de alto -> NDC no depende de la resolución del buffer de movimiento.
    bool smooth = abs(abs(input.tangentOS.w) - 2.0) < 0.5;
    float3 n = smooth ? input.tangentOS.xyz : input.normalOS;
    float2 dir = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldDir(n)).xy;
    float eyeDist = distance(positionWS, GetCameraPositionWS());
    float2 inkFade = _InkFadeOverride.y > 0.0 ? _InkFadeOverride.xy : _OutlineFadeDist.xy;
    float fade = 1.0 - smoothstep(inkFade.x, inkFade.y, eyeDist);
    float width = _OutlineWidth * fade * (1.0 - _InkOutlineOff) * (2.0 / 1080.0);
    if (width > 0.0 && dot(dir, dir) > 1e-10)
    {
        float2 offset = normalize(dir) * width;
        currentCS.xy += offset * currentCS.w;
        prevCS.xy += offset * prevCS.w;
    }

    output.currentCS = currentCS;
    output.prevCS = prevCS;
    output.positionCS = _MirrorCopy > 0.5 ? SpaceWarpCulledCS(currentCS) : currentCS;
    return output;
}

float4 StylizedMotionFrag(StylizedMotionVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    return SpaceWarpOutput(input.currentCS, input.prevCS);
}

#endif // SPELLSIM_STYLIZED_MOTION_VECTORS_INCLUDED
