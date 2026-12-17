// spacewarp (KI-253): piezas comunes del pase «XRMotionVectors» de Application SpaceWarp (Meta Quest, OpenXR «Application SpaceWarp»).
// URP (XRDepthMotionPass, antes de los pre-pases) dibuja con ese LightMode todo lo opaco (cola 0..2500) en un buffer chico de vectores
// de movimiento + profundidad; el runtime del visor lo usa para inventar el cuadro intermedio (36 -> 72). Lo que no tiene el pase toma
// el movimiento de la cámara a la profundidad del fondo (se ve a medio ritmo y «nada» con la cabeza).
// Misma cuenta que Packages/com.unity.render-pipelines.universal/ShaderLibrary/ObjectMotionVectors.hlsl (rama
// APPLICATION_SPACE_WARP_MOTION), pero sin LitInput.hlsl: cada shader declara su propio UnityPerMaterial (SRP Batcher) y su deformación.
// Antes de incluir: Core.hlsl y el CBUFFER del material.
#ifndef SPELLSIM_SPACEWARP_MOTION_INCLUDED
#define SPELLSIM_SPACEWARP_MOTION_INCLUDED

#ifndef APPLICATION_SPACE_WARP_MOTION
#define APPLICATION_SPACE_WARP_MOTION 1
#endif

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"

// ¿El objeto no debe aportar movimiento propio este cuadro? Renderer.motionVectorGenerationMode = ForceNoMotion (lo pone
// Rendering/MotionVectorReset al teletransportar algo): unity_MotionVectorsParams.y = 0. La cámara sí se mueve.
bool SpaceWarpNoObjectMotion()
{
    return unity_MotionVectorsParams.y == 0.0;
}

// Posición del cuadro anterior en espacio objeto: las mallas con piel traen la del cuadro anterior en TEXCOORD4
// (unity_MotionVectorsParams.x = 1, SkinnedMeshRenderer.skinnedMotionVectors); el resto, la misma.
float3 SpaceWarpPrevPositionOS(float3 positionOS, float3 positionOld)
{
    return (unity_MotionVectorsParams.x == 1.0 && !SpaceWarpNoObjectMotion()) ? positionOld : positionOS;
}

// Mundo del cuadro anterior para un punto en espacio objeto (matriz anterior; la actual si no hay movimiento propio).
float3 SpaceWarpPrevObjectToWorld(float3 prevPositionOS)
{
    float4x4 m = SpaceWarpNoObjectMotion() ? UNITY_MATRIX_M : UNITY_PREV_MATRIX_M;
    return mul(m, float4(prevPositionOS, 1.0)).xyz;
}

float4 SpaceWarpCurrentCS(float3 positionWS) { return mul(_NonJitteredViewProjMatrix, float4(positionWS, 1.0)); }
float4 SpaceWarpPrevCS(float3 prevPositionWS) { return mul(_PrevViewProjMatrix, float4(prevPositionWS, 1.0)); }

// Lo que escribe el pase: movimiento en NDC (xyz) y 1 en alfa (como URP Lit).
float4 SpaceWarpOutput(float4 currentCS, float4 prevCS)
{
    return float4(CalcAswNdcMotionVectorFromCsPositions(currentCS, prevCS), 1.0);
}

// Manda el vértice detrás del plano lejano (el triángulo entero se recorta antes de rasterizar): para lo que no debe escribir.
float4 SpaceWarpCulledCS(float4 positionCS)
{
    #if UNITY_REVERSED_Z
    positionCS.z = -positionCS.w;
    #else
    positionCS.z = 2.0 * positionCS.w;
    #endif
    return positionCS;
}

#endif // SPELLSIM_SPACEWARP_MOTION_INCLUDED
