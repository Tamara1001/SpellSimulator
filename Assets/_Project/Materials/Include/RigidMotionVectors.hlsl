// spacewarp (KI-253): pase «XRMotionVectors» para shaders opacos sin deformación de vértices (página del grimorio, luna del espejo).
// Antes de incluir: Core.hlsl y el mismo CBUFFER UnityPerMaterial que los otros pases del shader (si no, el SRP Batcher lo deja afuera).
// Ver SpaceWarpMotion.hlsl.
#ifndef SPELLSIM_RIGID_MOTION_VECTORS_INCLUDED
#define SPELLSIM_RIGID_MOTION_VECTORS_INCLUDED

#include "SpaceWarpMotion.hlsl"

struct RigidMotionAttributes
{
    float4 positionOS : POSITION;
    float3 positionOld : TEXCOORD4;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct RigidMotionVaryings
{
    float4 positionCS : SV_POSITION;
    float4 currentCS : TEXCOORD0;
    float4 prevCS : TEXCOORD1;
    UNITY_VERTEX_OUTPUT_STEREO
};

RigidMotionVaryings RigidMotionVert(RigidMotionAttributes input)
{
    RigidMotionVaryings output = (RigidMotionVaryings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    float3 prevOS = SpaceWarpPrevPositionOS(input.positionOS.xyz, input.positionOld);
    output.currentCS = SpaceWarpCurrentCS(TransformObjectToWorld(input.positionOS.xyz));
    output.prevCS = SpaceWarpPrevCS(SpaceWarpPrevObjectToWorld(prevOS));
    output.positionCS = output.currentCS;
    return output;
}

float4 RigidMotionFrag(RigidMotionVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    return SpaceWarpOutput(input.currentCS, input.prevCS);
}

#endif // SPELLSIM_RIGID_MOTION_VECTORS_INCLUDED
