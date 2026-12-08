using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Forma del mapa del modo Libre (GAME_DESIGN, "Libre"): un valle cerrado por montañas, con la torre sobre una
    /// loma, un lago con cascada, un campo de practica y caminos de tierra. Logica pura y determinista: la usa el
    /// generador del mapa (editor) y sirve en runtime para ubicar cosas sobre el terreno.
    /// Unidades en metros; origen en el centro del valle; Y arriba.
    /// </summary>
    public static class ValleyShape
    {
        // ---------------------------------------------------------------- layout
        public const float PlayableRadius = 68f;
        public const float MountainEnd = 96f;
        public const float HalfSize = 104f;

        // Montañas con aristas, canaletas y picos (Docs/Arte/spec_torre_entorno.md §1.1; prototipo torre_entorno.py).
        public const float SpurRadius = 4.5f, SpurHeight = 26f;        // aristas radiales que bajan de la cresta
        public const float GullyRadius = 9f, GullyDepth = 9f;          // canaletas a lo largo de la pendiente
        public const float PeakFreq = 0.028f, PeakHeight = 38f, PeakFrom = 80f;
        public const float MountainMainFrom = PlayableRadius + 8f;     // la ladera de roca empieza a 76 m
        public const float FootRadius = 75f, FootWidth = 4.5f, FootHeight = 11f;   // lomas del pie
        /// <summary>
        /// Escala de lo que sube la montaña (aristas, canaletas, lomas del pie y picos), pedido de Tamara 2026-12-07: «un poco más bajas».
        /// Cerca de la cascada no se baja (tiene que nacer a más de 15 m) y el piso de seguridad del borde no cambia: el valle sigue cerrado.
        /// </summary>
        public const float MountainScale = 0.8f;

        public static readonly Vector2 TowerCenter = new Vector2(0f, 16f);
        public const float HillRadius = 20f;
        public const float HillHeight = 4f;
        /// <summary>Meseta plana en lo alto de la loma (base de la torre).</summary>
        public const float HillPlateau = 9f;

        public static readonly Vector2 LakeCenter = new Vector2(-34f, -16f);
        public static readonly Vector2 LakeRadii = new Vector2(16f, 11f);
        public const float LakeDepth = 3.2f;
        /// <summary>Altura de la superficie del lago.</summary>
        public const float WaterLevel = -1.3f;

        /// <summary>Cascada: baja por la montaña desde WaterfallTop hasta WaterfallBase y sigue en arroyo hasta el lago.</summary>
        public static readonly Vector2 WaterfallTop = new Vector2(-79f, -37.5f);
        public static readonly Vector2 WaterfallBase = new Vector2(-57f, -27f);
        public static readonly Vector2 RiverEnd = new Vector2(-46f, -21.5f);
        public const float RiverHalfWidth = 2.2f;
        /// <summary>
        /// Pie de la cascada: donde termina la pendiente de la montaña sobre la linea de la cascada. Desde aca se cava el pozo y el
        /// arroyo (antes empezaba en <see cref="WaterfallBase"/> y la cascada caia sobre una meseta 1,3 m mas alta que el agua; Tamara 2026-12-07).
        /// </summary>
        public static readonly Vector2 FallFoot = Vector2.Lerp(WaterfallTop, WaterfallBase, FallFootT);
        /// <summary>Fraccion del recorrido WaterfallTop → WaterfallBase donde cae la cascada.</summary>
        public const float FallFootT = 0.36f;
        /// <summary>Cuanto se hunde bajo la superficie el final de la cinta de la cascada (m).</summary>
        public const float FallSink = 0.3f;
        /// <summary>Altura sobre el suelo de la cinta mientras baja por la montaña (m).</summary>
        public const float FallLift = 0.6f;

        public static readonly Vector2 FieldCenter = new Vector2(28f, -6f);
        public const float FieldRadius = 11f;

        public static readonly Vector2 Spawn = new Vector2(0f, -6f);

        /// <summary>Centro del Archivo (rotonda abierta; Docs/MAPA_FLUJO_PLAN.md §18). MapRestocker arma sus puestos de entrada aca.</summary>
        public static readonly Vector2 ArchiveCenter = new Vector2(0f, -46f);

        /// <summary>
        /// Portal del estudio: en el pasto adentro del lazo de caminos entre el Nexo y el laboratorio, fuera del camino
        /// (pedido de Tamara 2026-12-06; antes estaba sobre el camino torre-Nexo). Mira al norte (MapStructures.StudyPortal).
        /// </summary>
        public static readonly Vector2 StudyPortal = new Vector2(6.3f, -10.4f);

        /// <summary>
        /// Portal del Archivo (paso 8b, D17): en el centro de la rotonda, donde estaba la mesa (KI-200; antes iba al sur, a 6,6 m),
        /// mirando a la entrada norte (MapStructures.Archive). Atajo de vuelta al portal del estudio, frente a la torre.
        /// </summary>
        public static readonly Vector2 ArchivePortal = ArchiveCenter;

        /// <summary>
        /// Campos de fuego y viento (Docs/MAPA_FLUJO_PLAN.md, paso 6; coordenadas v2): terreno llano en un disco de <see cref="ElementFieldRadius"/>
        /// (plano hasta 70 % y suave hasta el borde, como el entrenamiento). Los caminos de <see cref="Paths"/> terminan en su borde.
        /// El de fuego se alejo 4 m del Archivo (KI-202: antes en (-18, -50)), para que su fuego no llegue a los papeles.
        /// </summary>
        public static readonly Vector2 FireFieldCenter = new Vector2(-22.5f, -47.5f), WindFieldCenter = new Vector2(26f, -34f);
        public const float ElementFieldRadius = 8f;

        /// <summary>Radio del aplanado del Archivo (plano hasta 70 %, 12,6 m): la rotonda mide 9 m y las tiendas de la entrada forman un arco a ~13 m.</summary>
        public const float ArchiveFlatRadius = 18f;

        /// <summary>
        /// Entrenamiento base (blancos, munecos, atril de papel y mesas): etapa 2 del recorrido (Docs/MAPA_FLUJO_PLAN.md, paso 2),
        /// a 20 m al sur-suroeste del nexo. Es el punto del atril; el frente mira al suroeste, hacia el hueco entre el lago y el
        /// bosque del sur (nada que apuntar: ni torre ni estructuras ni los campos de agua y fuego). Las mesas y el caballete quedan
        /// detras (al noreste), del lado del camino nexo-Archivo. Distribucion de los objetos: <see cref="TrainingLayout"/>.
        /// Antes estaba en (16, -46) con rumbo 150. FieldCenter NO cambia (lo usan torre, circulo, santuario...).
        /// </summary>
        public static readonly Vector2 TrainingOrigin = new Vector2(-6f, -25f);
        /// <summary>Frente (unitario, XZ) del entrenamiento: 225 grados de rumbo (x = sen, z = cos).</summary>
        public static readonly Vector2 TrainingForward = new Vector2(-0.70710678f, -0.70710678f);
        /// <summary>Radio del aplanado del entrenamiento (plano hasta 70 % y suave hasta el borde).</summary>
        public const float TrainingFlatRadius = 8f;

        /// <summary>
        /// Caminos de tierra: polilineas en XZ (Docs/MAPA_FLUJO_PLAN.md, paso 2b). Se definen ANTES que los sitios: MapStructures
        /// exige que cada estructura quede lejos de todo camino y CanPlantTree no planta arboles encima. Por eso cada rama
        /// termina en el BORDE de su zona (a radio + ~3,5 m del centro), no en el centro.
        /// Centros previstos: Archivo (0, -46) r 9; agua (-22, -30) r 5; fuego (-22,5, -47,5) r 8; tierra (20, -50) r 6; viento (26, -34) r 8.
        /// </summary>
        public static readonly Vector2[][] Paths =
        {
            // Columna vertebral: torre -> nexo -> (curva al este, por detras de las mesas del entrenamiento) -> Archivo.
            new[] { new Vector2(0f, 5f), Spawn, new Vector2(0f, -13f), new Vector2(4f, -19f), new Vector2(5.5f, -26f), new Vector2(4f, -32f), new Vector2(1f, -37f) },
            // Nexo -> orilla este del lago.
            new[] { Spawn, new Vector2(-12f, -10f), new Vector2(-21f, -14f) },
            // Archivo -> campo de agua: recto desde el arco oeste.
            new[] { new Vector2(-9f, -46f), new Vector2(-21.5f, -38.5f) },
            // Calle del bazar: fuego -> frente de los puestos del sur -> tierra (arranca en el borde del campo de fuego, KI-202).
            new[] { new Vector2(-16f, -52.4f), new Vector2(-12f, -55.5f), new Vector2(-5f, -58f), new Vector2(5f, -58f), new Vector2(12.5f, -56.5f) },
            // Puerta sur del Archivo -> calle del bazar.
            new[] { new Vector2(0f, -55.4f), new Vector2(0f, -58f) },
            // Archivo -> campo de tierra.
            new[] { new Vector2(9f, -46f), new Vector2(10.8f, -48.1f) },
            // Archivo -> campo de viento.
            new[] { new Vector2(8.2f, -42.2f), new Vector2(18.7f, -37.4f) },
            // Torre -> norte: baja de la meseta y se abre hacia la cabaña del norte y el puesto de suministros.
            new[] { new Vector2(1f, 26f), new Vector2(1f, 35f), new Vector2(1f, 41.5f), new Vector2(-1.8f, 42.8f) },
            new[] { new Vector2(1f, 41.5f), new Vector2(4.5f, 44f) },
            // Nexo -> laboratorio: termina en el borde de la plataforma (centro (20, -8), radio 5,2).
            new[] { Spawn, new Vector2(8f, -7f), new Vector2(14.2f, -7.7f) },

            // Circuito exterior (paso 11b, D26): une el late game en una vuelta que termina en la torre. Cada tramo esquiva los
            // sitios a radio + 3,6 m (la regla de MapStructures.Clear) y termina en el borde de lo que une; los portales son atajos.
            // Viento -> santuario, con desvio al circulo de piedras (por el oeste del peñasco 3).
            new[] { new Vector2(33.1f, -24.6f), new Vector2(37.5f, -26.5f), new Vector2(39.4f, -31.9f) },
            new[] { new Vector2(37.5f, -26.5f), new Vector2(38f, -19f), new Vector2(41.7f, -14.8f) },
            // Circulo -> atalaya, por el este del peñasco 2; llega al pie de la rampa.
            new[] { new Vector2(53f, -0.5f), new Vector2(54.8f, 8f), new Vector2(53.5f, 20f), new Vector2(46f, 32f), new Vector2(41.5f, 37.5f) },
            // Atalaya -> puesto de suministros (por el oeste de la atalaya, lejos de su rampa).
            new[] { new Vector2(29.5f, 41.5f), new Vector2(29.5f, 47f), new Vector2(22f, 47.5f), new Vector2(16.5f, 47f) },
            // Cabaña del norte -> cueva -> cabaña del bosque (pasa por el frente de la cueva sin entrar).
            new[] { new Vector2(-14.8f, 43f), new Vector2(-18f, 44f), new Vector2(-23f, 46f), new Vector2(-25.5f, 44f), new Vector2(-27f, 41.3f) },
            // Cabaña del bosque -> torre: sube la loma y se une al camino torre -> norte.
            new[] { new Vector2(-21.5f, 30.5f), new Vector2(-14f, 28f), new Vector2(-6f, 28.5f), new Vector2(1f, 30f) }
        };

        public const float PathWidth = 2.2f;

        // ---------------------------------------------------------------- altura

        public static float Height(float x, float z)
        {
            var p = new Vector2(x, z);
            float h = (Fbm(x * 0.035f, z * 0.035f, 3) - 0.5f) * 1.8f;

            // Loma de la torre: meseta plana arriba y ladera suave.
            float dHill = Vector2.Distance(p, TowerCenter);
            float hill = 1f - Smooth(HillPlateau, HillRadius, dHill);
            h = Mathf.Lerp(h, HillHeight, hill);

            // Campo de practica: plano.
            float field = 1f - Smooth(FieldRadius * 0.7f, FieldRadius, Vector2.Distance(p, FieldCenter));
            h = Mathf.Lerp(h, 0f, field);

            // Entrenamiento base: plano (5,6 m) y suave hasta 8 m.
            float training = 1f - Smooth(TrainingFlatRadius * 0.7f, TrainingFlatRadius, Vector2.Distance(p, TrainingOrigin));
            h = Mathf.Lerp(h, 0f, training);

            // Campos de fuego y viento: llanos.
            float fireField = 1f - Smooth(ElementFieldRadius * 0.7f, ElementFieldRadius, Vector2.Distance(p, FireFieldCenter));
            h = Mathf.Lerp(h, 0f, fireField);
            float windField = 1f - Smooth(ElementFieldRadius * 0.7f, ElementFieldRadius, Vector2.Distance(p, WindFieldCenter));
            h = Mathf.Lerp(h, 0f, windField);

            // Archivo: llano.
            float archive = 1f - Smooth(ArchiveFlatRadius * 0.7f, ArchiveFlatRadius, Vector2.Distance(p, ArchiveCenter));
            h = Mathf.Lerp(h, 0f, archive);

            // Lago: cuenca eliptica.
            float lake = LakeFactor(x, z);
            h -= LakeDepth * Smooth(1.15f, 0.45f, lake);

            // Arroyo: pozo al pie de la cascada (FallFoot) y cauce hasta el lago.
            float bed = Mathf.Min(SegmentDistance(p, FallFoot, WaterfallBase), SegmentDistance(p, WaterfallBase, RiverEnd));
            float river = 1f - Smooth(RiverHalfWidth, RiverHalfWidth + 2.5f, bed);
            h = Mathf.Lerp(h, WaterLevel - 1.2f, river);

            // Montañas: anillo que sube fuerte despues del area jugable.
            float r = p.magnitude;
            if (r <= PlayableRadius - 4f) return h;   // adentro todos los terminos valen 0 (y se ahorra el ruido en runtime)
            float m = Smooth(PlayableRadius - 4f, MountainEnd, r);
            float ridge = 34f + Fbm(x * 0.02f + 11f, z * 0.02f - 7f, 4) * 26f;
            float before = m * m * ridge;   // la montaña de antes (piso de seguridad)
            float m2 = Smooth(MountainMainFrom, MountainEnd + 2f, r);
            float mtn = m2 * m2 * ridge;
            float th = Mathf.Atan2(z, x), c = Mathf.Cos(th), s = Mathf.Sin(th);
            float riverD = RiverDistance(x, z);
            float spur = 1f - Mathf.Abs(2f * Fbm(c * SpurRadius + r * 0.012f + 9f, s * SpurRadius - r * 0.012f, 2) - 1f);
            mtn += (Mathf.Pow(Mathf.Max(0f, spur), 2.5f) - 0.28f) * SpurHeight * m2;
            float gully = Gully(x, z);
            mtn += (gully * gully - 0.4f) * GullyDepth * m * Smooth(PlayableRadius + 2f, PlayableRadius + 14f, r)
                 * Smooth(RiverHalfWidth + 4f, RiverHalfWidth + 12f, riverD);
            float foot = Mathf.Exp(-Sq((r - FootRadius) / FootWidth)) * FootHeight * (0.55f + 0.9f * Fbm(x * 0.05f - 20f, z * 0.05f + 6f, 2));
            // La loma entra de a poco desde 66 m: la cueva (esquinas a 68 m) tiene que seguir en piso casi plano (MapStructures.Find).
            mtn += foot * Smooth(PlayableRadius - 2f, PlayableRadius + 4f, r) * Smooth(RiverHalfWidth + 3f, RiverHalfWidth + 10f, riverD);
            float crest = 1f - Mathf.Abs(2f * Fbm(x * PeakFreq + 3f, z * PeakFreq - 5f, 2) - 1f);
            mtn += Mathf.Pow(Mathf.Max(0f, crest), 2.5f) * PeakHeight * Smooth(PeakFrom, MountainEnd + 4f, r);
            // Más bajas (MountainScale), salvo junto a la cascada, que conserva su altura.
            mtn *= Mathf.Lerp(1f, MountainScale, Smooth(RiverHalfWidth + 8f, RiverHalfWidth + 22f, riverD));
            // Piso cerca del borde: el cierre del valle (> 25 m a 94 m) y la cascada (> 15 m) siguen garantizados.
            h += Mathf.Max(mtn, before * 0.85f * Smooth(84f, 90f, r));
            return h;
        }

        /// <summary>Ruido de las canaletas, estirado a lo largo de la pendiente (bajo = fondo; lo usan tambien los pinos del pie).</summary>
        public static float Gully(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float th = Mathf.Atan2(z, x);
            return 1f - Mathf.Abs(2f * Fbm(Mathf.Cos(th) * GullyRadius + r * 0.03f, Mathf.Sin(th) * GullyRadius - r * 0.03f + 4f, 3) - 1f);
        }

        private static float Sq(float v) => v * v;

        /// <summary>Distancia normalizada al centro del lago (1 = orilla).</summary>
        public static float LakeFactor(float x, float z)
        {
            Vector2 d = new Vector2(x, z) - LakeCenter;
            return Mathf.Sqrt((d.x * d.x) / (LakeRadii.x * LakeRadii.x) + (d.y * d.y) / (LakeRadii.y * LakeRadii.y));
        }

        /// <summary>Distancia (m) al cauce del arroyo y a la cascada.</summary>
        public static float RiverDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            return Mathf.Min(SegmentDistance(p, WaterfallBase, RiverEnd), SegmentDistance(p, WaterfallTop, WaterfallBase));
        }

        /// <summary>Distancia (m) al camino mas cercano.</summary>
        public static float PathDistance(float x, float z)
        {
            var p = new Vector2(x, z);
            float best = float.MaxValue;
            foreach (var path in Paths)
                for (int i = 0; i + 1 < path.Length; i++)
                    best = Mathf.Min(best, SegmentDistance(p, path[i], path[i + 1]));
            return best;
        }

        // ---------------------------------------------------------------- color

        public static readonly Color Grass = new Color(0.36f, 0.62f, 0.24f);
        public static readonly Color GrassDark = new Color(0.26f, 0.5f, 0.2f);
        public static readonly Color Dirt = new Color(0.6f, 0.46f, 0.3f);
        public static readonly Color Sand = new Color(0.82f, 0.74f, 0.52f);
        public static readonly Color Rock = new Color(0.74f, 0.6f, 0.52f);
        public static readonly Color RockDark = new Color(0.55f, 0.46f, 0.42f);

        /// <summary>Color del suelo segun pendiente, altura, lago y caminos (estilo low-poly, por triangulo).</summary>
        public static Color GroundColor(float x, float z, float height, float slope)
        {
            float tone = Fbm(x * 0.08f, z * 0.08f, 2);
            Color c = Color.Lerp(GrassDark, Grass, tone);

            float lake = LakeFactor(x, z);
            if (lake < 1.25f) c = Color.Lerp(Sand, c, Smooth(1.0f, 1.25f, lake));
            float bank = SegmentDistance(new Vector2(x, z), WaterfallBase, RiverEnd);
            if (bank < RiverHalfWidth + 3f) c = Color.Lerp(Sand, c, Smooth(RiverHalfWidth, RiverHalfWidth + 3f, bank));

            float path = PathDistance(x, z);
            if (path < PathWidth) c = Color.Lerp(Dirt, c, Smooth(PathWidth * 0.5f, PathWidth, path));

            // Roca: pendiente fuerte o montaña alta.
            float rock = Mathf.Max(Smooth(0.45f, 0.7f, slope), Smooth(12f, 22f, height));
            Color stone = Color.Lerp(RockDark, Rock, tone);
            return Color.Lerp(c, stone, rock);
        }

        /// <summary>
        /// Cuanto de cada superficie hay en el suelo (mismas mezclas que GroundColor): x = arena, y = tierra, z = roca,
        /// w = tono del pasto (0 oscuro, 1 claro). El pasto es lo que sobra (1 - x - y - z). Lo usa el shader del suelo
        /// pintado (StylizedLit con _GROUND_TEX) para elegir la textura de cada triangulo.
        /// </summary>
        public static Vector4 GroundWeights(float x, float z, float height, float slope)
        {
            float tone = Fbm(x * 0.08f, z * 0.08f, 2);
            float grass = 1f, sand = 0f, dirt = 0f;

            float lake = LakeFactor(x, z);
            if (lake < 1.25f) Over(ref sand, Smooth(1.0f, 1.25f, lake), ref grass, ref dirt);
            float bank = SegmentDistance(new Vector2(x, z), WaterfallBase, RiverEnd);
            if (bank < RiverHalfWidth + 3f) Over(ref sand, Smooth(RiverHalfWidth, RiverHalfWidth + 3f, bank), ref grass, ref dirt);

            float path = PathDistance(x, z);
            if (path < PathWidth) Over(ref dirt, Smooth(PathWidth * 0.5f, PathWidth, path), ref grass, ref sand);

            float rock = Mathf.Max(Smooth(0.45f, 0.7f, slope), Smooth(12f, 22f, height));
            float keep = 1f - rock;
            return new Vector4(sand * keep, dirt * keep, rock, tone);
        }

        /// <summary>Color.Lerp(capa, c, t) en pesos: la capa toma (1 - t) y lo anterior se escala por t.</summary>
        private static void Over(ref float layer, float t, ref float other1, ref float other2)
        {
            layer = (1f - t) + layer * t;
            other1 *= t;
            other2 *= t;
        }

        /// <summary>Se pueden poner arboles aca (lejos de la torre, el lago, el campo, los caminos y la montaña).</summary>
        public static bool CanPlantTree(float x, float z)
        {
            var p = new Vector2(x, z);
            if (p.magnitude > MountainEnd - 18f) return false;
            if (Vector2.Distance(p, TowerCenter) < HillRadius - 2f) return false;
            if (LakeFactor(x, z) < 1.3f) return false;
            if (RiverDistance(x, z) < RiverHalfWidth + 4f) return false;
            if (Vector2.Distance(p, FieldCenter) < FieldRadius + 2f) return false;
            if (Vector2.Distance(p, Spawn) < 8f) return false;
            return PathDistance(x, z) > PathWidth + 2f;
        }

        // ---------------------------------------------------------------- utilidades

        /// <summary>
        /// Altura de la cinta de la cascada en la fraccion <paramref name="t"/> de su recorrido (0 = arriba, 1 = <see cref="FallFoot"/>):
        /// <see cref="FallLift"/> sobre el suelo mientras baja y, en el ultimo 15 %, entra al agua hasta <see cref="FallSink"/> bajo la superficie.
        /// </summary>
        public static float WaterfallRibbonY(float t, float surfaceY)
        {
            return Mathf.Lerp(surfaceY + FallLift, WaterLevel - FallSink, Smooth(0.85f, 1f, t));
        }

        public static float Smooth(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Ruido fractal 0..1 (Perlin de Unity, determinista).</summary>
        public static float Fbm(float x, float z, int octaves)
        {
            float sum = 0f, amplitude = 0.5f, frequency = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Mathf.PerlinNoise(x * frequency + 37.1f * i, z * frequency - 13.7f * i) * amplitude;
                norm += amplitude;
                amplitude *= 0.5f;
                frequency *= 2f;
            }
            return sum / norm;
        }

        private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
