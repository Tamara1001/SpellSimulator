// Low-poly estilizado para URP: color por vertice, luz principal suave (N·L con curva _LightCurve, sin bandas toon desde
// sin-celshading), sombras de URP, ambiente en tres tonos y niebla. Las normales planas vienen del mesh (vertices sin
// compartir). Apto Quest. _RimSharpness 0 = rim suave de siempre, 1 = rim ancho solo del lado iluminado. Pases DepthNormals propios
// para el contorno por aristas (OutlineRendererFeature). Con la keyword global _GRASS_BURN pinta el suelo quemado del
// incendio de pasto (BurntGround.hlsl).
Shader "SpellSimulator/StylizedLit"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.8, 0.78, 0.9, 1)
        // sin-celshading: luz suave = pow(N·L, _LightCurve). 1 = Lambert. Los materiales que tenian 2 bandas (mundo, suelo, techo,
        // roca) van en 1,6 para que el suelo y las paredes no cambien de brillo al sacar las bandas (MapBuilder.ApplyCelLook).
        _LightCurve ("Light curve (exponente de N·L)", Range(0.5, 3)) = 1
        _RimStrength ("Rim", Range(0, 1)) = 0.15
        // 0 = rim suave de siempre (pow 4); 1 = rim ancho solo del lado iluminado (sin-celshading: ya sin corte nitido).
        _RimSharpness ("Rim del lado del sol", Range(0, 1)) = 0
        _RimCut ("Rim Cut", Range(0.3, 0.95)) = 0.62
        // Genshin: la sombra conserva (o sube) la saturacion del color en vez de agrisarse. 1 = como antes.
        _ShadowSaturation ("Shadow Saturation", Range(0.5, 2)) = 1
        // Suelo pintado (solo materiales con la keyword: StylizedGround del terreno). Texturas del equipo proyectadas en
        // el mundo (el mesh no tiene UVs de textura); UV0 trae los pesos de superficie (ValleyShape.GroundWeights):
        // x arena, y tierra, z roca, w tono del pasto. Las texturas se importan sin sRGB, como el color de vertice.
        // Uno u otro (no los dos): Suelo = terreno con pesos en UV0; Roca = piedra en caras grises y musgo en las verdes.
        [Toggle(_GROUND_TEX)] _GroundTex ("Painted Ground", Float) = 0
        [Toggle(_ROCK_TEX)] _RockTexOn ("Painted Rock (rocas sueltas, estructuras)", Float) = 0
        [Toggle(_UV_TEX)] _UvTexOn ("Painted by UV (tejas del techo: UV0.xy, UV0.z = peso)", Float) = 0
        _UvTex ("UV texture (albedo)", 2D) = "white" {}
        [Normal] _UvNormal ("UV texture (normal)", 2D) = "bump" {}
        _UvNormalStrength ("UV normal strength", Range(0, 2)) = 1
        _GrassTex ("Grass (albedo)", 2D) = "white" {}
        _SandTex ("Sand (albedo)", 2D) = "white" {}
        _DirtTex ("Dirt (albedo)", 2D) = "white" {}
        _Earth2Tex ("Earth 2 (albedo, magenta en la mascara)", 2D) = "white" {}
        _RockTex ("Rock (albedo)", 2D) = "white" {}
        [Normal] _RockNormal ("Rock (normal)", 2D) = "bump" {}
        _GroundTiles ("Tile size m (grass, sand, dirt, rock)", Vector) = (4, 4, 3, 6)
        // Mascara pintada por el equipo (tex_ground_splat): 1 = la usa en vez de los pesos calculados.
        [Toggle] _UseSplat ("Use painted splat", Float) = 0
        _SplatTex ("Painted splat (R sand, G dirt, B rock, magenta earth 2, black grass)", 2D) = "black" {}
        _SplatRect ("Splat rect (minX, minZ, 1/sizeX, 1/sizeZ)", Vector) = (-104, -104, 0.0048077, 0.0048077)
        _RockNormalStrength ("Rock normal strength", Range(0, 2)) = 1
        _RockTint ("Rock tint (multiplica la textura de piedra)", Color) = (1, 1, 1, 1)
        _CrystalGlow ("Crystal glow (MPB de Crystallized: rgb color, a fuerza)", Color) = (0, 0, 0, 0)
        [Toggle] _RockObjectSpace ("Rock texture follows the object (rocas que se mueven)", Float) = 0
        _GrassTone ("Grass tone variation", Range(0, 0.5)) = 0.18
        _BumpDetail ("Normal map shading (sin bandas)", Range(0, 2)) = 0.9
        // Montañas (solo StylizedGround): color por altura y pendiente fuera del area jugable (spec_torre_entorno §1.3).
        [Toggle] _Mountain ("Mountain colors", Float) = 0
        // Quemado progresivo (FISICAS_PLAN F1): ElementReactive los pone por MaterialPropertyBlock. _BurnParams.x = avance
        // 0-1 del frente (0 = apagado, sin costo), .y = distancia maxima del origen al punto mas lejano (m), .z = ruido.
        _BurnOrigin ("Burn origin (world)", Vector) = (0, 0, 0, 0)
        _BurnParams ("Burn (progress, maxDist, noise)", Vector) = (0, 1, 0.25, 0)
        _CharColor ("Char color", Color) = (0.07, 0.055, 0.05, 1)
        _EmberColor ("Ember color", Color) = (1, 0.45, 0.1, 1)
        // Detalle triplanar elegido por el id guardado en el alfa del color de vertice (DetailClassifier).
        [Toggle(_DETAIL_TRIPLANAR)] _DetailOn ("Detail triplanar (id en alfa del vertice)", Float) = 0
        _DetailWood ("Detail Wood", 2D) = "white" {}
        _DetailPlaster ("Detail Plaster", 2D) = "white" {}
        _DetailStone ("Detail Stone", 2D) = "white" {}
        _DetailCloth ("Detail Cloth", 2D) = "white" {}
        _DetailMetal ("Detail Metal", 2D) = "white" {}
        _DetailPaper ("Detail Paper", 2D) = "white" {}
        _DetailPlanks ("Detail Planks", 2D) = "white" {}
        _DetailCobble ("Detail Cobble", 2D) = "white" {}
        _DetailScaleA ("Tile m (wood, plaster, stone, cloth)", Vector) = (1.6, 4, 3, 1.2)
        _DetailScaleB ("Tile m (metal, paper, planks, cobble)", Vector) = (1, 0.8, 2.4, 2.5)
        _DetailStrength ("Detail strength", Range(0, 1)) = 0.85
        _DetailFade ("Detail fade start/end m, min strength", Vector) = (8, 35, 0.35, 0)
        // Contorno de tinta (casco invertido, pass InkOutline). Normal suavizada en tangent.xyz con tangent.w = +-2 (LowPolyMesh).
        _OutlineColor ("Ink color", Color) = (0.118, 0.141, 0.2, 1)
        _OutlineWidth ("Ink width (px a 1080p)", Range(0, 4)) = 1.6
        _OutlineFadeDist ("Ink fade start/end m", Vector) = (12, 40, 0, 0)
        // Vaiven con el viento de ambiente (World/Ambient/AmbientWind): solo lo prenden los clones de runtime del pasto y de
        // las copas. 0 = apagado (un if uniforme, sin variantes nuevas). Metros que se mueve la punta con la rafaga media.
        _WindSway ("Wind sway (m en la punta)", Range(0, 0.5)) = 0
        _WindHeight ("Wind height ref (m sobre el suelo)", Range(0.1, 12)) = 1
        // Telas que flamean (World/Ambient/AmbientCloth): pivote en el borde de arriba, tela hacia -Y local, cara a +Z.
        // 0 = apagado. Metros que se ondula la punta y largo (m) en el que el flameo llega a pleno.
        _ClothFlutter ("Cloth flutter (m en la punta)", Range(0, 0.5)) = 0
        _ClothLength ("Cloth length ref (m)", Range(0.05, 4)) = 1
        // banderas25: aire (m) hasta la pared detras (-Z) y delante (+Z) de la tela; 0,5 = sin pared. Lo pone AmbientWind en el clon.
        _ClothGapBack ("Cloth gap back (m)", Range(0, 0.5)) = 0.5
        _ClothGapFront ("Cloth gap front (m)", Range(0, 0.5)) = 0.5
        // Culling del pase de sombra (opt-batcher). 0 = Off, igual que el UsePass de URP Lit sin _Cull que habia antes.
        [Enum(UnityEngine.Rendering.CullMode)] _ShadowCull ("Shadow cull", Float) = 0
        // Espejo falso (espejo18, PlanarMirror): solo las copias reflejadas del cuarto (materiales *_Reflejo) las cambian.
        // _MirrorCopy = 1: se ilumina en el punto original (refleja posicion, normal y vista) y se funde a la niebla del espejo.
        // _MirrorStencilComp = 3 (Equal): solo se dibuja dentro de la luna. En los demas materiales, 0 y 8 (Always): no cambia nada.
        [HideInInspector] _MirrorCopy ("Mirror copy", Float) = 0
        [HideInInspector] _MirrorStencilComp ("Mirror stencil comp", Float) = 8
        // spacewarp (KI-253): 0 = el material no aporta vectores de movimiento (Application SpaceWarp; URP lo usa como interruptor del pase).
        [HideInInspector] _XRMotionVectorsPass ("_XRMotionVectorsPass", Float) = 1.0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadowTint;
            float _LightCurve;
            float _RimStrength;
            float _RimSharpness;
            float _RimCut;
            float _ShadowSaturation;
            float4 _GroundTiles;
            float _UseSplat;
            float4 _SplatRect;
            float _RockNormalStrength;
            half4 _RockTint;
            half4 _CrystalGlow;
            float _RockObjectSpace;
            float _GrassTone;
            float _UvNormalStrength;
            float _BumpDetail;
            float _Mountain;
            float4 _BurnOrigin;
            float4 _BurnParams;
            half4 _CharColor;
            half4 _EmberColor;
            float _DetailOn;
            float4 _DetailScaleA;
            float4 _DetailScaleB;
            float _DetailStrength;
            float4 _DetailFade;
            half4 _OutlineColor;
            float _OutlineWidth;
            float4 _OutlineFadeDist;
            float _WindSway;
            float _WindHeight;
            float _ClothFlutter;
            float _ClothLength;
            float _ClothGapBack;
            float _ClothGapFront;
            float _MirrorCopy;
        CBUFFER_END

        // Global de calidad (GraphicsQualityApplier.SetInkOutline): 0 = contorno prendido, 1 = apagado.
        float _InkOutlineOff;
        // impostores / quest-shader (KI-253): fundido de la tinta por nivel de calidad (ImpostorField). xy = empieza / termina (m); y <= 0 =
        // el del material (_OutlineFadeDist). z = 1: mas alla del fin el casco se descarta (no se rasteriza); 0 = como siempre (se dibuja
        // con grosor 0). Sin setear vale 0: no cambia nada.
        float4 _InkFadeOverride;

        // Espejo falso (espejo18): globales del espejo activo (PlanarMirror). Plano xyz = normal, w = -dot(normal, punto);
        // la niebla del fondo del reflejo y el tramo (m detras de la luna) en el que las copias se funden a ella.
        float4 _MirrorPlane;
        float4 _MirrorFogColor;
        float4 _MirrorFade;
        float3 MirrorReflectPoint(float3 p) { return p - 2.0 * (dot(_MirrorPlane.xyz, p) + _MirrorPlane.w) * _MirrorPlane.xyz; }
        float3 MirrorReflectDir(float3 d) { return d - 2.0 * dot(_MirrorPlane.xyz, d) * _MirrorPlane.xyz; }

        // webgl-marcos (Rendering/LdrGlow, por cámara): 1 = esta cámara no hace tonemapping (sin HDR o sin post-proceso: WebGL en
        // Media, el visor). Los colores de vértice por encima de 1 (rejas de luz, runas, estandartes) se comprimen en vez de recortarse.
        half _GlowLdr;

        // Viento de ambiente (AmbientWind los pone cada frame): xz = direccion normalizada, y = rafaga 0..1, w = reloj del
        // viento (avanza mas rapido en las rafagas). _AmbientGroundTex: altura del suelo (R, half) sobre _AmbientGroundRect
        // (minX, minZ, 1/ancho, 1/largo), para saber cuanto sube cada vertice sobre el piso sin datos extra en la malla.
        float4 _AmbientWind;
        float4 _AmbientGroundRect;
        TEXTURE2D(_AmbientGroundTex);
        SAMPLER(sampler_AmbientGroundTex);

        // Suelo blando (Reactions/SoftGround, fisica-suelo2): cuanto se hundio (-) o subio (+) el suelo, en m (R, half) sobre
        // _SoftGroundRect (minX, minZ, 1/ancho, 1/largo). _SoftGroundOn = 0 sin suelo blando (global sin poner = 0). El pasto (con
        // vaiven) sigue el crater y, donde el suelo quedo de tierra, se entierra: no queda flotando.
        float4 _SoftGroundRect;
        float _SoftGroundOn;
        TEXTURE2D(_SoftGroundTex);
        SAMPLER(sampler_SoftGroundTex);

        // Flameo de tela en espacio objeto: cuanto mas lejos del pivote (mas abajo en -Y), mas se ondula sobre su normal (+Z),
        // con ondas que bajan por la tela y un empuje viento abajo en las rafagas. La fase sale de la posicion del objeto.
        // Ambiente 5: el desplazamiento depende solo de la altura y es lineal por tramos entre filas de CLOTH_ROW m; las mallas
        // de tela vienen cortadas en esas filas (Editor/Map/ClothSlicer), asi la superficie sigue la curva exacta y los adornos
        // (emblema, franjas, el Glow del estandarte) se mueven pegados a la tela. CLOTH_ROW = AmbientCloth.RowStep.
        #define CLOTH_ROW 0.1
        // banderas25: aire desde el cual no hay pared (= ClothWallMath.FreeGap; lo chequea ClothWallMathTests).
        #define CLOTH_FREE_GAP 0.5

        // (desplazamiento en +Z, subida en +Y) de la fila a la altura y.
        float2 ClothRowOffset(float y, float phase, float t, float gust, float push)
        {
            float w = saturate(-y / _ClothLength);
            float wave = sin(t * 3.1 + phase - y * 4.0) * 0.65 + sin(t * 5.3 + phase * 1.3 - y * 7.0) * 0.35;
            return float2((wave * (0.45 + 0.55 * gust) + push) * w, abs(push) * w * w * 0.5) * _ClothFlutter;
        }

        // banderas25 (= ClothWallMath.Limit): recorte suave hacia la pared, pendiente 1 al empezar y nunca la alcanza; sin pared, igual.
        float ClothLimit(float x, float gap)
        {
            if (gap >= CLOTH_FREE_GAP) return x;
            return gap * (1.0 - exp(-x / max(gap, 1e-4)));
        }

        // banderas25 (= ClothWallMath.Clamp): desplazamiento de una fila con la pared: menos amplitud cerca del muro y hacia el muro recortado
        // (flamea hacia afuera). Se aplica a cada fila ANTES de interpolar: la tela y sus adornos siguen pegados y la sombra igual (banderas22).
        float ClothWallClamp(float z)
        {
            z *= lerp(0.6, 1.0, saturate(min(_ClothGapBack, _ClothGapFront) / 0.2));
            return z >= 0.0 ? ClothLimit(z, _ClothGapFront) : -ClothLimit(-z, _ClothGapBack);
        }

        float3 ApplyClothOS(float3 positionOS)
        {
            UNITY_BRANCH
            if (_ClothFlutter > 0.0)
            {
                float3 origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float phase = dot(origin.xz, float2(0.31, 0.17));
                float t = _AmbientWind.w;
                float gust = _AmbientWind.y;
                float3 normalWS = TransformObjectToWorldDir(float3(0.0, 0.0, 1.0));
                float push = dot(_AmbientWind.xz, normalWS.xz) * (0.3 + 0.9 * gust);
                float y0 = floor(positionOS.y / CLOTH_ROW) * CLOTH_ROW;
                float k = saturate((positionOS.y - y0) / CLOTH_ROW);
                float2 r0 = ClothRowOffset(y0, phase, t, gust, push), r1 = ClothRowOffset(y0 + CLOTH_ROW, phase, t, gust, push);
                r0.x = ClothWallClamp(r0.x);
                r1.x = ClothWallClamp(r1.x);
                float2 o = lerp(r0, r1, k);
                positionOS.z += o.x;
                positionOS.y += o.y;
            }
            return positionOS;
        }

        float3 ApplyAmbientSway(float3 positionWS)
        {
            UNITY_BRANCH
            if (_WindSway > 0.0)
            {
                float2 uv = (positionWS.xz - _AmbientGroundRect.xy) * _AmbientGroundRect.zw;
                float ground = SAMPLE_TEXTURE2D_LOD(_AmbientGroundTex, sampler_AmbientGroundTex, uv, 0).r;
                float h = saturate((positionWS.y - ground) / _WindHeight);
                float weight = h * h;
                float phase = dot(positionWS.xz, float2(0.37, 0.23));
                float t = _AmbientWind.w;
                float wave = sin(t * 1.9 + phase) * 0.7 + sin(t * 3.7 + phase * 1.7) * 0.3;
                float gust = _AmbientWind.y;
                float2 dir = _AmbientWind.xz;
                float2 side = float2(-dir.y, dir.x);
                float push = 0.35 + 0.65 * gust + wave * (0.3 + 0.25 * gust);
                float2 offset = (dir * push + side * wave * 0.25) * (weight * _WindSway);
                positionWS.xz += offset;
                positionWS.y -= dot(offset, offset) * 0.5 / max(_WindHeight * h, 0.05);
                UNITY_BRANCH
                if (_SoftGroundOn > 0.5)
                {
                    float2 suv = (positionWS.xz - _SoftGroundRect.xy) * _SoftGroundRect.zw;
                    float soft = SAMPLE_TEXTURE2D_LOD(_SoftGroundTex, sampler_SoftGroundTex, suv, 0).r;
                    // Sigue el suelo y, donde ya es tierra (mas de ~4 cm corrido), baja medio metro: debajo del piso.
                    positionWS.y += soft - 0.5 * saturate((abs(soft) - 0.04) / 0.15);
                }
            }
            return positionWS;
        }

        // Normales de cara a _CameraNormalsTexture (contorno por aristas de OutlineRendererFeature).
        struct NormalsAttributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct NormalsVaryings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        NormalsVaryings NormalsVert(NormalsAttributes input)
        {
            NormalsVaryings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionCS = TransformWorldToHClip(ApplyAmbientSway(TransformObjectToWorld(ApplyClothOS(input.positionOS.xyz))));
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            return output;
        }

        half4 NormalsFrag(NormalsVaryings input) : SV_Target
        {
            float3 n = normalize(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
            float2 octNormalWS = PackNormalOctQuadEncode(n);
            float2 remapped = saturate(octNormalWS * 0.5 + 0.5);
            return half4(PackFloat2To888(remapped), 0.0);
            #else
            return half4(n, 0.0);
            #endif
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            // espejo18: la marca de la luna (bit 64). Con Always (todos los materiales salvo las copias *_Reflejo) no cambia nada.
            Stencil { Ref 64 ReadMask 64 WriteMask 0 Comp [_MirrorStencilComp] }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _GRASS_BURN
            // KI-253 (quest-shader): variante liviana del visor. Keyword global que prende GraphicsQualityApplier.SetLiteShading por
            // nivel; solo existe en plataformas moviles (Android / Quest, WebGL): en PC no duplica variantes. Ver STYLIZED_LITE abajo.
            #if defined(SHADER_API_MOBILE)
            #pragma multi_compile _ _STYLIZED_LITE
            #endif
            #if defined(_STYLIZED_LITE) && defined(_SHADOWS_SOFT)
            #undef _SHADOWS_SOFT   // liviana: una sola muestra de sombra (el Mobile_RPAsset ya las tiene duras; por si otro asset las prende)
            #endif
            // Liviana sin APV (el Mobile_RPAsset no usa APV): el ambiente (SH L2, ~30 operaciones) se calcula por vertice.
            #if defined(_STYLIZED_LITE) && !defined(PROBE_VOLUMES_L1) && !defined(PROBE_VOLUMES_L2)
            #define STYLIZED_LITE_VERTEX_SH
            #endif
            // luz26c: variantes de Adaptive Probe Volumes (URP las descarta si el RPAsset no usa APV).
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "BurntGround.hlsl"
            #include "ProbeAmbient.hlsl"
            // Precision de la luz y el rim: half en la liviana (el doble de rapido en Adreno), float como siempre en la completa.
            #if defined(_STYLIZED_LITE)
            #define LREAL half
            #define LREAL3 half3
            #else
            #define LREAL float
            #define LREAL3 float3
            #endif
            #pragma shader_feature_local _ _GROUND_TEX _ROCK_TEX _UV_TEX
            #pragma shader_feature_local_fragment _ _DETAIL_TRIPLANAR

            #if defined(_DETAIL_TRIPLANAR)
            TEXTURE2D(_DetailWood); SAMPLER(sampler_DetailWood);
            TEXTURE2D(_DetailPlaster); SAMPLER(sampler_DetailPlaster);
            TEXTURE2D(_DetailStone); SAMPLER(sampler_DetailStone);
            TEXTURE2D(_DetailCloth); SAMPLER(sampler_DetailCloth);
            TEXTURE2D(_DetailMetal); SAMPLER(sampler_DetailMetal);
            TEXTURE2D(_DetailPaper); SAMPLER(sampler_DetailPaper);
            TEXTURE2D(_DetailPlanks); SAMPLER(sampler_DetailPlanks);
            TEXTURE2D(_DetailCobble); SAMPLER(sampler_DetailCobble);

            // Muestra triplanar del mapa de detalle (canal r): en movil toma solo el eje dominante (1 muestra).
            half DetailSample(TEXTURE2D_PARAM(tex, smp), float3 positionWS, float3 n, float tile)
            {
                float3 p = positionWS / max(tile, 1e-4);
                float3 an = abs(n);
                #if defined(SHADER_API_MOBILE)
                // Una sola muestra y una sola salida (webgl-marcos: con tres return el compilador de GLES avisaba «potentially
                // uninitialized variable (DetailSample)»). El plano se elige sin ramas.
                float2 uv = an.y >= an.x && an.y >= an.z ? p.xz : (an.x >= an.z ? p.zy : p.xy);
                half sampled = SAMPLE_TEXTURE2D(tex, smp, uv).r;
                return sampled;
                #else
                float3 w = pow(an, 4);
                w /= max(w.x + w.y + w.z, 1e-5);
                return SAMPLE_TEXTURE2D(tex, smp, p.zy).r * w.x
                     + SAMPLE_TEXTURE2D(tex, smp, p.xz).r * w.y
                     + SAMPLE_TEXTURE2D(tex, smp, p.xy).r * w.z;
                #endif
            }

            // Si la malla trae UV2 de detalle (DetailGrain: x = a lo ancho, y = a lo largo de la veta, z = 1) se usa eso: la veta
            // sigue a la pieza y no a los ejes del mundo. Las texturas tienen la veta a lo largo de v.
            #if defined(_STYLIZED_LITE)
            // Liviana (KI-253): con el ternario de abajo el compilador hace las DOS muestras (UV2 y plano) y despues elige; aca se elige
            // la UV y se muestrea una vez. Mismo resultado que el camino movil de DetailSample.
            half DetailSampleLite(TEXTURE2D_PARAM(tex, smp), float4 duv, float3 positionWS, float3 n, float tile)
            {
                float inv = 1.0 / max(tile, 1e-4);
                float3 p = positionWS * inv;
                float3 an = abs(n);
                float2 planar = an.y >= an.x && an.y >= an.z ? p.xz : (an.x >= an.z ? p.zy : p.xy);
                float2 uv = duv.z > 0.5 ? duv.xy * inv : planar;
                return SAMPLE_TEXTURE2D(tex, smp, uv).r;
            }
            #define DETAIL_SAMPLE(T, tile) DetailSampleLite(TEXTURE2D_ARGS(T, sampler##T), duv, positionWS, n, tile)
            #else
            #define DETAIL_SAMPLE(T, tile) (duv.z > 0.5                 ? SAMPLE_TEXTURE2D(T, sampler##T, duv.xy / max(tile, 1e-4)).r                 : DetailSample(TEXTURE2D_ARGS(T, sampler##T), positionWS, n, tile))
            #endif

            // Aplica la textura de detalle segun el id (0..15) guardado en el alfa del vertice; 1..8 muestrean y el resto no modifica el albedo.
            void ApplyDetail(float3 positionWS, float3 n, float4 duv, half alpha, inout half3 albedo)
            {
                int id = clamp((int)floor(alpha * 16.0), 0, 15);
                // KI-254: la distancia al ojo va ANTES de las ramas. En estereo (instancing de un solo pase) _WorldSpaceCameraPos es
                // unity_StereoWorldSpaceCameraPos[unity_StereoEyeIndex]; leido despues de la cadena [branch] con return, fxc (D3D11 con
                // la plataforma en Android, half = min16float) dejaba el indice sin inicializar: X8000 «relative index ... uninitialized».
                float dist = distance(positionWS, GetCameraPositionWS());
                half d = 1.0;
                [branch]
                if (id == 1) d = DETAIL_SAMPLE(_DetailWood, _DetailScaleA.x);
                else if (id == 2) d = DETAIL_SAMPLE(_DetailPlaster, _DetailScaleA.y);
                else if (id == 3) d = DETAIL_SAMPLE(_DetailStone, _DetailScaleA.z);
                else if (id == 4) d = DETAIL_SAMPLE(_DetailCloth, _DetailScaleA.w);
                else if (id == 5) d = DETAIL_SAMPLE(_DetailMetal, _DetailScaleB.x);
                else if (id == 6) d = DETAIL_SAMPLE(_DetailPaper, _DetailScaleB.y);
                else if (id == 7)
                {
                    // Sin UV2, en pisos horizontales los tablones proyectan solo desde arriba (p.xz) para mantener el patron uniforme.
                    if (duv.z <= 0.5 && abs(n.y) > 0.7)
                        d = SAMPLE_TEXTURE2D(_DetailPlanks, sampler_DetailPlanks, positionWS.xz / max(_DetailScaleB.z, 1e-4)).r;
                    else
                        d = DETAIL_SAMPLE(_DetailPlanks, _DetailScaleB.z);
                }
                else if (id == 8) d = DETAIL_SAMPLE(_DetailCobble, _DetailScaleB.w);
                else return;

                float k = lerp(1.0, _DetailFade.z, smoothstep(_DetailFade.x, _DetailFade.y, dist));
                albedo *= lerp(1.0, d, _DetailStrength * k);
            }
            #endif

            #if defined(_GROUND_TEX) || defined(_ROCK_TEX)
            TEXTURE2D(_GrassTex); SAMPLER(sampler_GrassTex);
            TEXTURE2D(_RockTex); SAMPLER(sampler_RockTex);
            TEXTURE2D(_RockNormal); SAMPLER(sampler_RockNormal);

            // Roca triplanar (la roca vive en pendientes y caras de todos lados) con su mapa de normales (whiteout): la luz
            // marca las grietas. weight mezcla la normal de la cara con la de la textura.
            half3 RockTriplanar(float3 positionWS, inout float3 n, half weight)
            {
                #if defined(_STYLIZED_LITE)
                // Liviana (KI-253): una sola muestra del plano dominante y sin mapa de normales (6 muestras -> 1). La roca conserva
                // su pintura; se pierde el relieve de luz de las grietas (_BumpDetail) y la mezcla suave en las aristas a 45°.
                float3 an = abs(n);
                float3 pl = positionWS / _GroundTiles.w;
                float2 uvl = an.y >= an.x && an.y >= an.z ? pl.xz : (an.x >= an.z ? pl.zy : pl.xy);
                return SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, uvl).rgb;
                #else
                float3 w = pow(abs(n), 4);
                w /= (w.x + w.y + w.z);
                float3 p = positionWS / _GroundTiles.w;
                half3 rock = SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, p.zy).rgb * w.x
                           + SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, p.xz).rgb * w.y
                           + SAMPLE_TEXTURE2D(_RockTex, sampler_RockTex, p.xy).rgb * w.z;
                half3 tx = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, p.zy), _RockNormalStrength);
                half3 ty = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, p.xz), _RockNormalStrength);
                half3 tz = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, p.xy), _RockNormalStrength);
                tx = half3(tx.xy + n.zy, abs(tx.z) * n.x);
                ty = half3(ty.xy + n.xz, abs(ty.z) * n.y);
                tz = half3(tz.xy + n.xy, abs(tz.z) * n.z);
                float3 bumped = normalize(tx.zyx * w.x + ty.xzy * w.y + tz.xyz * w.z);
                n = normalize(lerp(n, bumped, weight));
                return rock;
                #endif
            }
            #endif

            #if defined(_ROCK_TEX)
            // Rocas y estructuras de piedra (StylizedRock): las caras grises (poca saturacion) toman la piedra conservando
            // el brillo de su color de vertice; las verdes (musgo) toman el pasto; el resto (madera, tela) queda igual.
            static const half kStoneVertexLum = 0.55;   // gris de piedra de MapBuilder.RockMesh (0.58, 0.55, 0.52)
            void PaintedRock(float3 positionWS, inout float3 n, half3 c, inout half3 albedo)
            {
                const half3 lum = half3(0.299, 0.587, 0.114);
                half sat = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
                half stoneW = 1 - smoothstep(0.12, 0.22, sat);
                half mossW = smoothstep(0.1, 0.2, c.g - max(c.r, c.b));
                [branch]
                if (mossW > 0.01)
                {
                    half3 moss = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, positionWS.xz / _GroundTiles.x).rgb;
                    albedo = lerp(albedo, moss, mossW);
                }
                [branch]
                if (stoneW > 0.01)
                {
                    // torre17: las rocas de los hechizos de tierra se mueven y giran; con _RockObjectSpace la piedra va pegada al
                    // objeto (espacio local escalado a metros, normal por la inversa transpuesta) y no «resbala» sobre la roca.
                    // Las del mapa (estaticas, en batching) siguen en espacio mundo.
                    float3 p = positionWS;
                    float3 nr = n;
                    float3 axisScale = 1;
                    bool objectSpace = _RockObjectSpace > 0.5;
                    if (objectSpace)
                    {
                        float3x3 m = (float3x3)UNITY_MATRIX_M;
                        axisScale = max(float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22)), 1e-4);
                        p = mul(UNITY_MATRIX_I_M, float4(positionWS, 1)).xyz * axisScale;
                        nr = normalize(mul(n, m) / axisScale);
                    }
                    half3 rock = RockTriplanar(p, nr, stoneW) * _RockTint.rgb * (dot(c, lum) / kStoneVertexLum);
                    #if !defined(_STYLIZED_LITE)   // la liviana no toca la normal (sin mapa de normales)
                    n = objectSpace ? normalize(mul(nr * axisScale, (float3x3)UNITY_MATRIX_I_M)) : nr;
                    #endif
                    albedo = lerp(albedo, rock, stoneW);
                }
            }
            #endif

            #if defined(_UV_TEX)
            TEXTURE2D(_UvTex); SAMPLER(sampler_UvTex);
            TEXTURE2D(_UvNormal); SAMPLER(sampler_UvNormal);

            // Textura por UV (tejas del techo: UV redonda que arma TowerBuilder). uv.z es el peso: 0 deja el color de vertice
            // (aro dorado, aguja, bandera). El mapa de normales usa una base tangente sacada de las derivadas en pantalla, asi
            // funciona aunque la malla este en batching estatico (sin tangentes ni matriz de objeto).
            void PaintedUV(float3 positionWS, inout float3 n, float4 uv, inout half3 albedo)
            {
                half w = saturate(uv.z);
                float2 st = uv.xy;
                #if defined(_STYLIZED_LITE)
                // Liviana (KI-253): solo el color de las tejas, sin mapa de normales ni base tangente por derivadas.
                albedo = lerp(albedo, SAMPLE_TEXTURE2D(_UvTex, sampler_UvTex, st).rgb, w);
                return;
                #endif
                // Las derivadas se calculan siempre (fuera de cualquier rama) para que sean validas en todo el quad.
                float3 dp1 = ddx(positionWS), dp2 = ddy(positionWS);
                float2 duv1 = ddx(st), duv2 = ddy(st);
                half3 tex = SAMPLE_TEXTURE2D(_UvTex, sampler_UvTex, st).rgb;
                half3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_UvNormal, sampler_UvNormal, st), _UvNormalStrength);
                albedo = lerp(albedo, tex, w);
                float3 dp2perp = cross(dp2, n), dp1perp = cross(n, dp1);
                float3 t = dp2perp * duv1.x + dp1perp * duv2.x;
                float3 b = dp2perp * duv1.y + dp1perp * duv2.y;
                float invMax = rsqrt(max(max(dot(t, t), dot(b, b)), 1e-12));
                float3 bumped = normalize(t * invMax * tn.x + b * invMax * tn.y + n * tn.z);
                n = normalize(lerp(n, bumped, w));
            }
            #endif

            #if defined(_GROUND_TEX)
            TEXTURE2D(_SandTex); SAMPLER(sampler_SandTex);
            TEXTURE2D(_DirtTex); SAMPLER(sampler_DirtTex);
            TEXTURE2D(_SplatTex); SAMPLER(sampler_SplatTex);
            TEXTURE2D(_Earth2Tex); SAMPLER(sampler_Earth2Tex);

            // Ruido de valor 0..1 sin textura (borde irregular de la nieve).
            float GroundHash(float2 cell)
            {
                return frac(sin(dot(cell, float2(12.9898, 78.233))) * 43758.5453);
            }

            float GroundNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(GroundHash(i), GroundHash(i + float2(1, 0)), f.x),
                            lerp(GroundHash(i + float2(0, 1)), GroundHash(i + float2(1, 1)), f.x), f.y);
            }

            // Manchas de roca pintadas en la pradera (revision-pc1, «suelo con manchas grises»). La mascara del equipo tiene manchas azules
            // (roca) de borde liso en el valle; con la piedra gris y sin pasto 3D se leian como charcos lavanda hundidos. En el valle el
            // borde se ondula (la mascara se lee corrida hasta 0,8 m), el pasto se mete en islas y la piedra va marron como las rocas.
            // Hash sin seno (da lo mismo en la CPU): GroundSplat.cs repite estas cuentas para no poner pasto 3D sobre la roca.
            float SplatHash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            float SplatNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(SplatHash(i), SplatHash(i + float2(1, 0)), f.x),
                            lerp(SplatHash(i + float2(0, 1)), SplatHash(i + float2(1, 1)), f.x), f.y);
            }

            // 1 en el valle, 0 en la montaña (de 58 a 66 m del centro): ahi la mascara queda como la pinto el equipo.
            half SplatValley(float2 top)
            {
                return 1 - saturate((length(top) - 58) / 8);
            }

            // Roca de la montaña: arenisca calida, fria en lo empinado y arriba, y cavidad (tono = concavidad, solo en el anillo).
            half3 MountainRock(half3 rock, float r, float y, half nz, half tone)
            {
                rock *= lerp(half3(1, 1, 1), half3(0.86, 0.84, 0.90), saturate((0.9 - nz) / 0.7));
                rock *= half3(1.22, 1.12, 0.96);
                half3 cavity = tone < 0.5
                    ? lerp(half3(1.20, 1.12, 0.98), half3(1, 1, 1), smoothstep(0.12, 0.5, tone))
                    : lerp(half3(1, 1, 1), half3(0.58, 0.58, 0.76), smoothstep(0.5, 0.9, tone));
                rock *= lerp(half3(1, 1, 1), cavity, saturate((r - 70) / 4));
                rock *= lerp(half3(1, 1, 1), half3(0.86, 0.88, 1.0), saturate((y - 35) / 30));
                return rock;
            }

            // Pasto, arena y tierra son suelo casi plano: una sola proyeccion desde arriba (1 muestra cada una).
            void PaintedGround(float3 positionWS, inout float3 n, float4 s, out half3 albedo)
            {
                float2 top = positionWS.xz;
                // Mascara pintada a mano vista desde arriba (R arena, G tierra, B roca, magenta = R y B juntos: tierra 2,
                // negro pasto): reemplaza los pesos calculados del UV0 (el tono del pasto, s.w, se conserva).
                half earth2 = 0;
                half valley = SplatValley(top);
                [branch]
                if (_UseSplat > 0.5)
                {
                    float2 warp = (float2(SplatNoise(top * 0.55 + 17.3), SplatNoise(top * 0.55 - 41.7)) - 0.5) * 1.6 * valley;
                    half3 painted = SAMPLE_TEXTURE2D(_SplatTex, sampler_SplatTex, (top + warp - _SplatRect.xy) * _SplatRect.zw).rgb;
                    earth2 = min(painted.r, painted.b);
                    painted.rb -= earth2;
                    painted.b *= 1 - 0.85 * smoothstep(0.55, 0.75, SplatNoise(top * 0.35 + 5.1)) * valley;   // islas de pasto
                    half total = painted.r + painted.g + painted.b + earth2;
                    half norm = 1.0 / max(1.0, total);
                    painted *= norm;
                    earth2 *= norm;
                    s.xyz = painted;
                }
                half3 grass = SAMPLE_TEXTURE2D(_GrassTex, sampler_GrassTex, top / _GroundTiles.x).rgb;
                grass *= 1 + (s.w - 0.5) * 2 * _GrassTone;   // manchas claras/oscuras del pasto (rompe la repeticion)
                bool mountain = _Mountain > 0.5;
                float r = length(top), y = positionWS.y;
                half nz = n.y;   // normal suave, antes del relieve de la roca
                if (mountain) grass *= lerp(half3(1, 1, 1), half3(0.62, 0.78, 0.66), saturate((y - 7) / 14));   // pasto alpino
                half3 sand = SAMPLE_TEXTURE2D(_SandTex, sampler_SandTex, top / _GroundTiles.y).rgb;
                half3 dirt = SAMPLE_TEXTURE2D(_DirtTex, sampler_DirtTex, top / _GroundTiles.z).rgb;
                half grassW = saturate(1 - s.x - s.y - s.z - earth2);
                albedo = grass * grassW + sand * s.x + dirt * s.y;
                [branch]
                if (earth2 > 0.01)
                    albedo += SAMPLE_TEXTURE2D(_Earth2Tex, sampler_Earth2Tex, top / _GroundTiles.z).rgb * earth2;

                [branch]
                if (s.z > 0.01)
                {
                    half3 rock = RockTriplanar(positionWS, n, s.z);
                    if (mountain) rock = MountainRock(rock, r, y, nz, s.w);
                    rock = lerp(rock, rock * _RockTint.rgb, valley);   // en el valle, marron como las rocas sueltas (piedras-flores14)
                    albedo += rock * s.z;
                }

                [branch]
                if (mountain)
                {
                    // Pie de la montaña: pradera alpina sobre la roca de la mascara (ahi va el bosque).
                    half foot = saturate((r - 66) / 6) * (1 - saturate((y - 20) / 16)) * saturate((nz - 0.35) / 0.4);
                    albedo = lerp(albedo, grass * half3(0.55, 0.70, 0.58), foot);
                    // Nieve: por altura (linea irregular) y solo en lo que mira arriba. La linea bajo de 40 a 33 m con las montañas
                    // (ValleyShape.MountainScale = 0,8), para que los picos sigan nevados.
                    float snowLine = 33 + (GroundNoise(top * 0.05) - 0.5) * 20;
                    half snow = saturate((y - snowLine) / 14) * saturate((nz - 0.25) / 0.4);
                    albedo = lerp(albedo, half3(0.95, 0.97, 1.0), snow);
                }
            }
            #endif

            // Quemado que avanza desde el punto de impacto: carbon adentro del frente, borde de brasas que brilla. El borde
            // es irregular (hash del mundo) para que no sea un circulo perfecto. Devuelve la emision.
            half3 ApplyBurnFront(float3 positionWS, inout half3 albedo)
            {
                float maxDist = max(_BurnParams.y, 0.05);
                float jitter = frac(sin(dot(floor(positionWS * 9.0), float3(12.9898, 78.233, 37.719))) * 43758.5453);
                float d = distance(positionWS, _BurnOrigin.xyz) + (jitter - 0.5) * _BurnParams.z * maxDist;
                float front = _BurnParams.x * maxDist * 1.15;
                float band = 0.16 * maxDist;
                float charW = 1.0 - smoothstep(front - band, front, d);
                float ember = smoothstep(front - band * 1.2, front - band * 0.4, d) * (1.0 - smoothstep(front - band * 0.4, front + band * 0.2, d));
                // Al terminar (avance cerca de 1) las brasas se apagan: queda ceniza.
                float fade = 1.0 - smoothstep(0.85, 1.0, _BurnParams.x);
                half lum = dot(albedo, half3(0.299, 0.587, 0.114));
                half3 charred = lerp(_CharColor.rgb, half3(lum, lum, lum) * 0.25 + _CharColor.rgb, 0.4);
                albedo = lerp(albedo, charred, saturate(charW) * 0.93);
                return _EmberColor.rgb * ember * fade * 1.6;
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                #if defined(_GROUND_TEX) || defined(_UV_TEX)
                float4 surface : TEXCOORD0;
                #endif
                float4 detailUV : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : COLOR;
                float fog : TEXCOORD2;
                #if defined(_GROUND_TEX) || defined(_UV_TEX)
                float4 surface : TEXCOORD3;
                #endif
                float4 detailUV : TEXCOORD4;
                #if defined(STYLIZED_LITE_VERTEX_SH)
                half3 ambient : TEXCOORD5;   // liviana: SH del cielo por vertice (exacto en caras planas)
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = ApplyAmbientSway(TransformObjectToWorld(ApplyClothOS(input.positionOS.xyz)));
                VertexPositionInputs pos = (VertexPositionInputs)0;
                pos.positionWS = positionWS;
                pos.positionCS = TransformWorldToHClip(positionWS);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.color = input.color * _BaseColor;
                // Niebla por distancia real al ojo, no por la profundidad de vista (positionCS.z): con esa, en el Quest (~100° de campo)
                // una montaña a 150 m tenía 50 % de niebla al mirarla de frente y 20 % en el borde, y se aclaraba al girar la cabeza.
                output.fog = ComputeFogFactorZ0ToFar(distance(positionWS, GetCameraPositionWS()));
                #if defined(_GROUND_TEX) || defined(_UV_TEX)
                output.surface = input.surface;
                #endif
                output.detailUV = input.detailUV;
                #if defined(STYLIZED_LITE_VERTEX_SH)
                // La copia del espejo (espejo18) se ilumina con la normal reflejada, igual que en el fragment.
                float3 ambientN = _MirrorCopy > 0.5 ? MirrorReflectDir(output.normalWS) : output.normalWS;
                output.ambient = SampleSH(normalize(ambientN));
                #endif
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 viewWS = GetWorldSpaceViewDir(input.positionWS);
                float mirrorDepth = 0;
                // espejo18: la copia reflejada del cuarto (detras de la luna) se pinta y se ilumina en el punto original, con su
                // normal y la vista reflejadas: misma sombra, mismas texturas proyectadas en el mundo y mismo rim que el original.
                [branch]
                if (_MirrorCopy > 0.5)
                {
                    mirrorDepth = -(dot(_MirrorPlane.xyz, input.positionWS) + _MirrorPlane.w);
                    input.positionWS = MirrorReflectPoint(input.positionWS);
                    input.normalWS = MirrorReflectDir(input.normalWS);
                    viewWS = MirrorReflectDir(viewWS);
                }
                float3 n = normalize(input.normalWS);
                float3 faceN = n;
                half3 albedo = input.color.rgb;
                #if defined(_DETAIL_TRIPLANAR)
                ApplyDetail(input.positionWS, n, input.detailUV, input.color.a, albedo);
                #endif
                #if defined(_GROUND_TEX)
                PaintedGround(input.positionWS, n, input.surface, albedo);
                #elif defined(_UV_TEX)
                PaintedUV(input.positionWS, n, input.surface, albedo);
                #elif defined(_ROCK_TEX)
                PaintedRock(input.positionWS, n, albedo, albedo);
                #endif
                half3 burnGlow = 0;
                [branch]
                if (_BurnParams.x > 0.001) burnGlow = ApplyBurnFront(input.positionWS, albedo);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                float4 shadowCoord = float4(GetNormalizedScreenSpaceUV(input.positionCS), 0, 1);
                #else
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #endif
                // URP funde la sombra al acercarse al límite de distancia desde el ojo.
                Light light = GetMainLight(shadowCoord, input.positionWS, half4(1, 1, 1, 1));

                // Luz suave (sin-celshading: antes bandas toon), multiplicada por la sombra. Sale de la cara; el relieve del
                // mapa de normales suma aparte. Sin mapa de normales n == faceN y el termino es 0.
                LREAL ndl = saturate(dot(faceN, light.direction));
                #if defined(_STYLIZED_LITE)
                // Liviana: ndl^c ~ ndl * lerp(1, ndl, c - 1), exacta en c = 1 y 2; con la curva de todos los materiales (1,6) el
                // error maximo es 0,025 (sin log2/exp2 por pixel).
                LREAL diffuse = ndl * lerp(1.0, ndl, (LREAL)_LightCurve - 1.0);
                #else
                float diffuse = pow(ndl, _LightCurve);
                #endif
                #if defined(_GROUND_TEX)
                // Las laderas lejanas usan N·L puro, como antes (no cambia el brillo de la montaña).
                float mountainFade = _Mountain * smoothstep(55.0, 110.0, distance(input.positionWS, GetCameraPositionWS()));
                diffuse = lerp(diffuse, ndl, mountainFade);
                #endif
                #if defined(_STYLIZED_LITE)
                LREAL lit = saturate(diffuse) * light.shadowAttenuation;   // liviana: sin mapas de normales, n == faceN
                #else
                float bump = (dot(n, light.direction) - dot(faceN, light.direction)) * _BumpDetail;
                float lit = saturate(diffuse + bump) * light.shadowAttenuation;
                #endif

                // Ambiente: cielo arriba, suelo abajo (SH de URP); con APV, la luz horneada del lugar (luz26c).
                #if defined(STYLIZED_LITE_VERTEX_SH)
                half3 ambient = input.ambient;
                #else
                half3 ambient = StylizedAmbient(input.positionWS, n, input.positionCS);
                #endif
                half3 emission = 0;
                #if defined(_GRASS_BURN)
                emission = ApplyBurntGround(input.positionWS, n, albedo);
                #endif
                half3 shade = albedo * ambient * _ShadowTint.rgb;
                half shadeLum = dot(shade, half3(0.299, 0.587, 0.114));
                shade = max(0, lerp(shadeLum.xxx, shade, _ShadowSaturation));
                half3 col = lerp(shade, albedo * light.color, saturate(lit));

                // Luces adicionales (velas, faroles, magia): difusas, sin bandas.
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light extra = GetAdditionalLight(lightIndex, input.positionWS);
                    col += albedo * extra.color * extra.distanceAttenuation * saturate(dot(n, extra.direction) * 0.8 + 0.2);
                LIGHT_LOOP_END
                #endif

                // Borde iluminado suave para separar siluetas.
                LREAL3 view = normalize(viewWS);
                LREAL fresnel = 1 - saturate(dot((LREAL3)n, view));
                LREAL fresnel2 = fresnel * fresnel;
                LREAL softRim = fresnel2 * fresnel2;
                // sin-celshading: el rim del lado del sol ya no tiene corte nitido (transicion de 0,4 alrededor de _RimCut); conserva
                // mas o menos la misma energia que el corte de antes para que las siluetas no se apaguen.
                LREAL sunRim = smoothstep((LREAL)_RimCut - 0.2, (LREAL)_RimCut + 0.2, fresnel) * (0.25 + 0.75 * saturate(lit));
                // KI-165: en caras casi horizontales (el suelo) el rim del lado del sol dibujaba un anillo que seguia a la camara.
                // Ahi vuelve al rim suave.
                LREAL flatFace = smoothstep(0.7, 0.92, (LREAL)n.y);
                LREAL rim = lerp(softRim, sunRim, (LREAL)_RimSharpness * (1 - flatFace)) * (LREAL)_RimStrength;
                col += rim * light.color + emission + burnGlow;
                // Cristalizado (cristales18): borde celeste por fresnel y un poco de luz propia; sin MPB vale 0.
                col += _CrystalGlow.rgb * (_CrystalGlow.a * (0.22 + 1.4 * fresnel2));

                // Brillos (color de vértice HDR) sin tonemapping: 1 - e^-x conserva el tono (lavanda) en vez del violeta saturado plano.
                half glow = saturate((max(input.color.r, max(input.color.g, input.color.b)) - 1.0) * 4.0) * _GlowLdr;
                #if defined(_STYLIZED_LITE)
                [branch] if (glow > 0.0)   // liviana: las tres exp solo en los brillos (rejas, runas), no en todo el mundo
                #endif
                {
                    half3 squeezed = 1.0 - exp(-max(col, 0.0));
                    half peak = max(squeezed.r, max(squeezed.g, squeezed.b));
                    squeezed = lerp(squeezed, peak.xxx, 0.45 * peak);   // nucleo caliente (LdrGlowMath.CoreWhite): se lee como luz, no como pintura
                    col = lerp(col, squeezed, glow);
                }

                col = MixFog(col, input.fog);
                // espejo18: el fondo del reflejo se funde a la niebla del espejo (lo de lejos no se copia).
                if (_MirrorCopy > 0.5) col = lerp(col, _MirrorFogColor.rgb, smoothstep(_MirrorFade.x, _MirrorFade.y, mirrorDepth));
                return half4(col, 1);
            }
            ENDHLSL
        }

        // Sombras propias (opt-batcher): antes era UsePass "Universal Render Pipeline/Lit/ShadowCaster", que trae el CBUFFER de
        // URP Lit y deja todo el shader fuera del SRP Batcher. Este pase reproduce aquel: mismo sesgo (ApplyShadowBias), mismo
        // recorte de z y el mismo culling (el Cull [_Cull] de Lit, sin _Cull en estos materiales, daba 0 = Off: _ShadowCull = 0).
        // La sombra del vaiven sigue quieta, como antes (son centimetros); para que se mueva, pasar positionWS por ApplyAmbientSway.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_ShadowCull]

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
            };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                // banderas22: la sombra sigue el flameo de la tela (misma onda, fase y filas que los otros pases). Antes la tela y sus
                // adornos se movian pero su sombra quedaba quieta encima: las manchas de sombra de los adornos se corrian sobre la tela
                // a otro ritmo. Sin _ClothFlutter (todo lo que no es tela) no cambia nada.
                float3 positionWS = TransformObjectToWorld(ApplyClothOS(input.positionOS.xyz));
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        // Profundidad propia (antes UsePass de URP Lit) para que coincida con el vaiven del viento.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            DepthVaryings DepthVert(DepthAttributes input)
            {
                DepthVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformWorldToHClip(ApplyAmbientSway(TransformObjectToWorld(ApplyClothOS(input.positionOS.xyz))));
                return output;
            }

            half DepthFrag(DepthVaryings input) : SV_Target
            {
                return input.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }

        // En Deferred los materiales solo-forward escriben normales con este LightMode.
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            ENDHLSL
        }

        // Contorno de tinta estilo Witch Hat Atelier: casco invertido extruido en pantalla (ancho en px, constante con la
        // distancia) que se desvanece lejos. Extruye por la normal suavizada (tangent, ver LowPolyMesh) para no abrir grietas
        // en las aristas de las mallas de normales planas.
        Pass
        {
            Name "InkOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Stencil { Ref 64 ReadMask 64 WriteMask 0 Comp [_MirrorStencilComp] }   // espejo18 (ver ForwardLit)
            Cull Front
            ZWrite On
            ZTest LEqual
            // El casco va un poco hacia atras: en mallas con caras dobles (la misma cara con las dos vueltas) la copia
            // invertida no tapa con tinta a la cara visible.
            Offset 1, 1
            HLSLPROGRAM
            #pragma vertex InkVert
            #pragma fragment InkFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            struct InkAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct InkVaryings
            {
                float4 positionCS : SV_POSITION;
                half3 color : TEXCOORD0;   // quest-shader: tinta ya mezclada con la niebla en el vertice (el fragment no calcula nada)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            InkVaryings InkVert(InkAttributes input)
            {
                InkVaryings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = ApplyAmbientSway(TransformObjectToWorld(ApplyClothOS(input.positionOS.xyz)));
                float4 positionCS = TransformWorldToHClip(positionWS);
                // Solo las mallas de LowPolyMesh marcan tangent.w = +-2; el resto extruye por la normal plana.
                bool smooth = abs(abs(input.tangentOS.w) - 2.0) < 0.5;
                float3 n = smooth ? input.tangentOS.xyz : input.normalOS;
                float3 nCS = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldDir(n));
                float eyeDist = distance(positionWS, GetCameraPositionWS());
                float2 inkFade = _InkFadeOverride.y > 0.0 ? _InkFadeOverride.xy : _OutlineFadeDist.xy;
                float fade = 1.0 - smoothstep(inkFade.x, inkFade.y, eyeDist);
                float width = _OutlineWidth * (_ScreenParams.y / 1080.0) * fade * (1.0 - _InkOutlineOff);
                float2 dir = nCS.xy;
                // Sin linea el casco queda pegado a la malla (sus caras traseras quedan detras de las delanteras). No se "colapsa"
                // el vertice: un triangulo con vertices colapsados y otros no se estira sobre toda la pantalla.
                if (width > 0.0 && dot(dir, dir) > 1e-10)
                    positionCS.xy += normalize(dir) * width * positionCS.w * (2.0 / _ScreenParams.y);
                // quest-shader: con _InkFadeOverride.z = 1, el casco mas alla del fin del fundido (grosor 0, no aporta linea) se manda
                // detras del plano lejano: el triangulo entero queda recortado antes de rasterizar. Uno que cruza el limite solo se aleja
                // (nunca tapa nada). Opcional porque en mallas abiertas vistas de atras el casco de grosor 0 hoy se ve como tinta.
                if (_InkFadeOverride.z > 0.5 && eyeDist >= inkFade.y)
                {
                    #if UNITY_REVERSED_Z
                    positionCS.z = -positionCS.w;
                    #else
                    positionCS.z = 2.0 * positionCS.w;
                    #endif
                }
                output.positionCS = positionCS;
                // Niebla radial, como el pase principal; la mezcla va por vertice (antes por pixel: igual en niebla lineal).
                output.color = MixFog(_OutlineColor.rgb, ComputeFogFactorZ0ToFar(eyeDist));
                return output;
            }

            half4 InkFrag(InkVaryings input) : SV_Target
            {
                return half4(input.color, 1);
            }
            ENDHLSL
        }

        // spacewarp (KI-253): vectores de movimiento + profundidad para Application SpaceWarp del visor (URP XRDepthMotionPass). Dibuja la
        // malla con el viento y la tela, ENSANCHADA como el casco de tinta: el contorno toma el movimiento de su objeto (sin estela de tinta).
        // Ver Include/StylizedMotionVectors.hlsl.
        Pass
        {
            Name "XRMotionVectors"
            Tags { "LightMode" = "XRMotionVectors" }
            ColorMask RGBA
            Stencil { WriteMask 1 Ref 1 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex StylizedMotionVert
            #pragma fragment StylizedMotionFrag
            #pragma multi_compile_instancing
            #include "Include/StylizedMotionVectors.hlsl"
            ENDHLSL
        }
    }
}
