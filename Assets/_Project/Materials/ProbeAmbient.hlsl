#ifndef SPELLSIMULATOR_PROBE_AMBIENT_INCLUDED
#define SPELLSIMULATOR_PROBE_AMBIENT_INCLUDED

// luz26c: ambiente de StylizedLit / StylizedFoliage. Con Adaptive Probe Volumes (keyword PROBE_VOLUMES_L1/L2, lo prende URP cuando el
// RPAsset usa APV y la escena tiene datos horneados) cada píxel toma la luz horneada de su lugar: el rincón de la biblioteca, el
// interior del lab o el bosque quedan más oscuros y cálidos que la pradera, y lo dinámico recibe lo mismo que la pared de al lado.
// Sin APV (o fuera de los volúmenes) es el SH de siempre (Trilight del cielo). Incluir después de Lighting.hlsl.
half3 StylizedAmbient(float3 positionWS, half3 normalWS, float4 positionCS)
{
#if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
    return SampleProbeVolumePixel(half3(0, 0, 0), positionWS, normalWS, GetWorldSpaceNormalizeViewDir(positionWS), positionCS.xy);
#else
    return SampleSH(normalWS);
#endif
}

#endif
