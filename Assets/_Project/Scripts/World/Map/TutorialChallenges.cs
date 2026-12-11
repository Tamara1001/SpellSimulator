using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>Que tiene que pasar en el entorno para que un ejercicio de cartel cuente como logrado.</summary>
    public enum ChallengeGoal
    {
        /// <summary>Aparece un cuerpo de tierra nuevo (roca, muro, estaca).</summary>
        EarthBody,
        /// <summary>Una roca nueva queda en el aire, casi quieta, un rato despues del lanzamiento.</summary>
        RockFloats,
        /// <summary>Alguno de los blancos se desplaza al menos <see cref="TutorialChallenges.MoveThreshold"/>.</summary>
        TargetsMoved,
        /// <summary>Alguno de los blancos termina dentro de un volumen de agua (el lago).</summary>
        TargetsInWater,
        /// <summary>Alguno de los blancos se prende fuego.</summary>
        TargetsBurning,
        /// <summary>Algo se prende fuego cerca del lienzo (pasto, leña, objetos).</summary>
        FireNear,
        /// <summary>Alguno de los blancos se eleva y se sostiene en el aire.</summary>
        TargetsLifted,
        /// <summary>Alguno de los blancos pasa por el aro del campo de viento.</summary>
        TargetThroughRing,
        /// <summary>Se rompe una malla (MeshBreaker) cerca del punto apuntado.</summary>
        WallBroken,
        /// <summary>Sale un hechizo de luz que apunta a la lampara (<see cref="TutorialChallenge.AimPoint"/>, regla <see cref="LightCatchRules"/>).</summary>
        LampLit,
        /// <summary>El primer blanco arranca prendido fuego (lo prende el harness) y el hechizo lo apaga.</summary>
        FireOut,
        /// <summary>Aparece un cuerpo de tierra nuevo que sale disparado (al menos <see cref="TutorialChallenges.ThrowSpeed"/>).</summary>
        RockThrown,
        /// <summary>Aparece un cristal nuevo (esquirla o cupula: <see cref="CrystalTimedVisual"/>; no son ExpiringBody).</summary>
        CrystalBody,
        /// <summary>Alguno de los blancos (objeto suelto con ElementReactive fracturable) se rompe: <c>State.Broken</c>, o desaparece.</summary>
        TargetsBroken,
        /// <summary>El suelo blando bajo el papel acostado se hunde (SoftGround.OffsetAt) al menos <see cref="TutorialChallenges.SinkDepth"/>.</summary>
        GroundSunk,
    }

    /// <summary>Como se pone el lienzo: un papel que el jugador acomoda (parado o acostado) o un lienzo fijo del sitio.</summary>
    public enum ChallengeCanvas { PaperUpright, PaperFlat, Fixed }

    /// <summary>
    /// Un ejercicio que pide un cartel: que sello dibujar, donde pondria el lienzo un jugador y que tiene que pasar en el entorno.
    /// Las posiciones son locales a la raiz del sitio (<see cref="Site"/>, +Z = frente del sitio, Y relativo al suelo de ese punto).
    /// </summary>
    public sealed class TutorialChallenge
    {
        public string Id;
        /// <summary>Raiz del sitio en la escena (p. ej. «Struct_WaterLab»).</summary>
        public string Site;
        /// <summary>Cartel que pide el ejercicio (para el informe).</summary>
        public string Sign;
        public string Sigil;
        /// <summary>Signo (uno solo, repartido parejo) o null si el sello es solo el sigilo.</summary>
        public string SignId;
        public int SignCount;
        /// <summary>Angulo del primer signo (grados; 270 = abajo del anillo, como en las recetas de un signo).</summary>
        public float SignAngle = 270f;
        /// <summary>
        /// El sello (plaquita, plantilla y harness) se dibuja con los trazos de <see cref="Recipe"/> en vez de «un tipo de signo repartido parejo»:
        /// para los hechizos con signos girados o mezclados (Remolino, Muro de viento, Ola). tutoext30 fase B.
        /// </summary>
        public bool DrawFromRecipe;
        public ChallengeCanvas Canvas;
        /// <summary>Nombre del lienzo fijo (solo con <see cref="ChallengeCanvas.Fixed"/>).</summary>
        public string FixedCanvas;
        /// <summary>Caballete movible que sostiene ese lienzo (o null): quien dibuja lo gira hacia el blanco antes de dibujar.</summary>
        public string Easel;
        /// <summary>Centro del papel (local al sitio; Y sobre el suelo).</summary>
        public Vector3 CanvasAt;
        /// <summary>Hacia donde tiene que salir el hechizo (local al sitio). Para un papel acostado, hacia arriba.</summary>
        public Vector3 Aim = Vector3.forward;
        /// <summary>
        /// Grados que el papel PARADO se inclina hacia abajo para compensar el chorro de un signo suelto (columna o dispersion sola): el signo
        /// desvia el chorro ~55° del normal hacia el borde de arriba del dibujo (medido, tutoext30), asi que con el papel mirando al blanco
        /// el hechizo pasa por encima. 0 = simetrico (dos signos) o sin signo. Lo usa MapTutorialStations.AimOf.
        /// </summary>
        public float AimLift;
        /// <summary>Donde se para el jugador (local al sitio; Y sobre el suelo).</summary>
        public Vector3 StandAt;
        public ChallengeGoal Goal;
        /// <summary>Nombres de los objetos de la escena que sirven de blanco (cajas, muñecos, leña).</summary>
        public string[] Targets = new string[0];
        /// <summary>Segundos que se espera el resultado despues de lanzar.</summary>
        public float Wait = 4f;
        /// <summary>
        /// El papel representa un lienzo FIJO del sitio (caballete ya apuntado o lienzo de piso, Docs/TUTORIALES_PLAN.md): las torpezas de pose
        /// no lo giran ni lo corren; el que se corre es el jugador, como con un lienzo fijo.
        /// </summary>
        public bool Anchored = true;
        /// <summary>Lleva la plantilla fantasma dibujada en el lienzo (Archivo). Sin ella (zonas), el sello se muestra en el cartel.</summary>
        public bool Guided;
        /// <summary>Receta de Data/Spells con exactamente el mismo sello (o null si no hay): lo verifica un test.</summary>
        public string Recipe;
        /// <summary>Punto apuntado (local al sitio; Y sobre el suelo) para los objetivos sin cuerpo (la lampara).</summary>
        public Vector3 AimPoint;
        /// <summary>Si es mayor que 0, masa (kg) que se les da a los blancos (cajas livianas del plan; la escena todavia trae las de 6 kg).</summary>
        public float TargetMass;
        /// <summary>El primer blanco se apoya sobre el lienzo acostado (la caja que la levitacion tiene que subir).</summary>
        public bool TargetOnCanvas;
        /// <summary>False = no llego al 80 % al medirlo (HarnessTutorials 2026-12-07): se sigue midiendo, pero no tiene atril ni pagina.</summary>
        public bool Offered = true;
        /// <summary>
        /// Tutorialcito de un juguete de fisica (Docs/TUTORIALCITOS_JUGUETES.md): sin farolito de «hecho» ni premio; la respuesta es el
        /// juguete. El harness lo mide igual (que el sello salga y el juguete reaccione), pero no se le muestra al jugador.
        /// </summary>
        public bool Toy;
        /// <summary>Linea del cartelito de un juguete («Probá: …»), debajo de la plaquita con el sello. textos24: tres renglones cortos escritos (el cartelito no corta solo).</summary>
        public string Hint;
        /// <summary>El objeto en <see cref="AimPoint"/> es el prisma del rincon: destella si le pasa cerca un hechizo de cristal (PrismFlash).</summary>
        public bool PrismFlash;
        /// <summary>Al lado del lienzo va la mesita de las runas: una runa de piedra que se repone y el farolito «la runa disparo» (RuneLessonLamp).</summary>
        public bool RuneLesson;
    }

    /// <summary>
    /// Una forma de hacerlo «mal» como lo haria una persona: pulso tembloroso, glifos chicos, anillo con hueco, papel girado,
    /// inclinado o corrido. Los desvios de pose solo se aplican a papeles (un lienzo fijo no se mueve: se mueve el jugador).
    /// </summary>
    public struct ChallengeVariant
    {
        public string Label;
        /// <summary>Temblor del trazo (0..LabSealSpec.MaxTremor).</summary>
        public float Tremor;
        public float SigilScale, SignLength, RingGapDeg;
        /// <summary>Giro sobre el eje vertical y cabeceo del papel (grados).</summary>
        public float YawDeg, PitchDeg;
        /// <summary>Corrimiento del papel (local al lienzo: x lateral, y vertical, z hacia el blanco).</summary>
        public Vector3 Offset;
        public int Seed;
        /// <summary>Se informa pero no cuenta para «sencillo» (p. ej. el anillo abierto: por canon no se lanza).</summary>
        public bool Informative;
    }

    /// <summary>
    /// Catalogo de ejercicios del Archivo y de los carteles de los campos (tierra, agua, fuego, viento) y las variaciones con que se prueban en masa
    /// (HarnessTutorials). Es data: si cambia un cartel o un sitio, se cambia aca. La torre-tutorial la cubre el harness con su geometria.
    /// </summary>
    public static class TutorialChallenges
    {
        /// <summary>Fraccion de variantes que tienen que salir para considerar el ejercicio «sencillo de completar».</summary>
        public const float PassRate = 0.8f;

        /// <summary>
        /// Altura minima (m sobre el suelo) del centro de un papel PARADO ofrecido (KI-170, prueba en Quest 2026-12-07): mas abajo no se
        /// puede dibujar de pie en VR (KI-198: subido a 1,25; los ofrecidos quedan a 1,3 m). Los papeles acostados en el piso quedan donde estan (decision de Tamara, 2026-12-07).
        /// </summary>
        public const float MinUprightCanvasHeight = 1.25f;

        /// <summary>Desplazamiento minimo (m) de un blanco para contar como «movido».</summary>
        public const float MoveThreshold = 0.4f;

        /// <summary>Altura minima (m) sobre su punto de partida para contar como «elevado».</summary>
        public const float LiftThreshold = 0.35f;

        public const string EarthSite = "Struct_EarthWorkshop", WaterSite = "Struct_WaterLab", FireSite = "Struct_FireField", WindSite = "Struct_WindField";
        /// <summary>
        /// «Sitio» de los juguetes sin sitio propio (puente del arroyo, barquitos): la raiz Map, en el origen y sin giro, asi que las
        /// posiciones son de mundo (MapTutorialStations.At toma el suelo del terreno en ese punto).
        /// </summary>
        public const string WorldSite = "Map";

        // Juguetes de fisica (Logs/tanda/fisica2..6): nombres de sus objetos en la escena.
        private static readonly string[] BridgePlanks = { "RopeBridge_Arroyo_Plank_4", "RopeBridge_Arroyo_Plank_5", "RopeBridge_Arroyo_Plank_6", "RopeBridge_Arroyo_Plank_7" };
        private static readonly string[] CampfireLogs = { "Campfire_Logs" };
        private static readonly string[] Boats = { "Boat_0", "Boat_1", "Boat_2", "Boat_3" };
        private static readonly string[] WindCrateC = { "WindField_Crate_C" };
        // tutoext30 fase B: blancos de los ejercicios nuevos de viento (la caja D la arma MapStructures.WindField).
        private static readonly string[] WindCrateB = { "WindField_Crate_B" }, WindGrassLeaves = { "WindField_Leaf_6", "WindField_Leaf_7", "WindField_Leaf_8", "WindField_Leaf_9" }, WindCrateBC = { "WindField_Crate_B", "WindField_Crate_C" };
        private static readonly string[] WindFeathers = { "WindField_Feather_0", "WindField_Feather_1", "WindField_Feather_2" };
        private static readonly string[] MillBucket = { "WindField_Windmill_Bucket" };

        private static readonly string[] EarthCrates = { "EarthCrate_A", "EarthCrate_B", "EarthCrate_C" };
        private static readonly string[] LakeTargets = { "LabCrate_A", "LabCrate_B", "LabBarrel" };
        private static readonly string[] LakeCrates = { "LabCrate_A", "LabCrate_B" };
        private static readonly string[] FireTargets = { "FireTarget_Stakes_FireField", "FireTarget_Dummy_FireField", "FireTarget_Woodpile_FireField" };
        private static readonly string[] WindCrates = { "WindField_Crate_A", "WindField_Crate_B", "WindField_Crate_C" };

        private static List<TutorialChallenge> all;

        /// <summary>Todos los ejercicios, en el orden de los carteles.</summary>
        public static IReadOnlyList<TutorialChallenge> All => all ??= Build();

        /// <summary>Velocidad minima (m/s) de una roca nueva para contar como «disparada».</summary>
        public const float ThrowSpeed = 3f;

        public const string ArchiveSite = "Struct_Archive";
        /// <summary>Raiz de la tienda de runas del bazar (MapRestocker.Shop): frente = -Z local; la demo de runas ocupa x -1,7..1,7, z -1,1..-4,8.</summary>
        public const string RuneShopSite = "Tienda de runas";
        private static readonly string[] ArchiveCrate = { "Archive_Crate" };
        private static readonly string[] ArchiveFeathers = { "Archive_Feather_0", "Archive_Feather_1", "Archive_Feather_2" };
        /// <summary>Bloque de piedra rompible sobre la arena (lo arma MapTutorialStations; la estaca esta fundida en la malla estatica del Archivo).</summary>
        public const string ArchiveCrushBlock = "Archive_CrushBlock";
        /// <summary>Donde va el bloque (local al Archivo; Y = base sobre el suelo) y su tamaño.</summary>
        public static readonly Vector3 ArchiveCrushBlockAt = new Vector3(-3.20f, 0f, 5.91f), ArchiveCrushBlockSize = new Vector3(0.3f, 0.4f, 0.3f);
        private static readonly string[] ArchiveStake = { ArchiveCrushBlock };

        // Destruccion en el Taller de piedra (info8, pedido de Tamara 2026-12-08): tierra + crush, el unico signo de romper del diccionario.
        // Coordenadas del marco del taller (x derecha, z hacia el muro del fondo, que esta en z 5,6). Los blancos los arma
        // MapTutorialStations (EnsureEarthCrushRock / EnsureEarthCrushWall) con los componentes que paso fisica.
        public const string EarthCrushRock = "Tut_Earth_CrushRock", EarthCrushWall = "Tut_Earth_CrushWall";
        /// <summary>Roca suelta (centro en el piso) que se pulveriza: a la izquierda del patio, delante de las cajas.</summary>
        public static readonly Vector3 EarthCrushRockAt = new Vector3(-2.5f, 0f, 4.0f);
        public const float EarthCrushRockSize = 0.6f;
        /// <summary>Murito aparte (no la pared del taller: fisica pide no cortar el edificio) a 1,2 m delante del muro del fondo.</summary>
        /// fisica-ki216 (KI-216): en z 4,2 pisaba los bolos A (uno quedaba adentro del murito) y la linea de la roca de los bolos (z 4,4):
        /// la roca rebotaba en el murito y movia los B. Corrido a z 3,4 (el papel y quien dibuja, lo mismo); sigue a 1,4 m del papel.
        public static readonly Vector3 EarthCrushWallAt = new Vector3(2.7f, 0f, 3.4f), EarthCrushWallSize = new Vector3(1.2f, 1.1f, 0.3f);
        private static readonly string[] EarthRock = { EarthCrushRock }, EarthWallTarget = { EarthCrushWall };
        /// <summary>
        /// Papel acostado del piso que se hunde (info8-suelo): AFUERA del taller, del lado IZQUIERDO, en el pasto, y quien dibuja del lado
        /// del taller: con el sello en el piso el crater NO cae debajo del papel sino ADELANTE (SealFrame.Outward = el borde de arriba del
        /// dibujo, lejos de quien dibuja; centro a 0,7 radios de la esfera del crush, radio del crater 1 a 2,2 m), o sea hacia -x, lejos del
        /// taller. Fisica: el crater no se hace con algo fijo con collider a menos de ~1,15 radios de su centro. Tanda 11: el lado derecho
        /// esta ocupado por la rampa de los bolos (z 3,7-5,1 desde x 5,2) y el cartel Sign_Bowling (6,0; 2,5).
        /// </summary>
        public static readonly Vector3 EarthSinkAt = new Vector3(-7.0f, 0.03f, 2.0f), EarthSinkStand = new Vector3(-5.8f, 0f, 2.0f);
        /// <summary>Hasta donde (m, delante del papel) puede caer el centro del crater; el harness mide en esa linea.</summary>
        public const float SinkReach = 2.6f;
        /// <summary>Hundimiento minimo (m) para dar por hecho el ejercicio (fisica: el crater del crush tiene 0,6-0,9 m de hondo).</summary>
        public const float SinkDepth = 0.3f;
        private static readonly string[] LakeBarrel = { "LabBarrel" };
        private static readonly string[] FireWoodpile = { "FireTarget_Woodpile_FireField" };
        private static readonly string[] WindCrateA = { "WindField_Crate_A" };
        /// <summary>Las de la rafaga: la A queda apoyada en el lienzo de levitar (MapTutorialStations).</summary>
        private static readonly string[] WindGustCrates = { "WindField_Crate_B", "WindField_Crate_C" };

        /// <summary>Masa (kg) de las cajas livianas que pide el plan (el viento no mueve las de 6 kg: KI-150).</summary>
        public const float LightCrateMass = 0.5f;

        private static List<TutorialChallenge> Build()
        {
            var up = Vector3.up;
            return new List<TutorialChallenge>
            {
                // ---- Archivo (Docs/TUTORIALES_PLAN.md, grupo A): plantilla dibujada. Marco local de Struct_Archive (+Z norte, +X este).
                // Variantes: prisma en (-6.18, -2.07) a 1,17 m; lampara de pie en (-5.77, -2.93), pantalla a 1,36 m. Dos atriles: (-4.9, -0.9) al
                // prisma y (-4.6, -3.4) a la lampara (lejos del atril del libro, en (-3.88, -1.61)).
                new TutorialChallenge { Id = "archive.light", Site = ArchiveSite, Sign = "Sign_Archive_1", Sigil = "light", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Guided = true,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-4.6f, 1.3f, -3.4f), Aim = new Vector3(-1.17f, 0.06f, 0.47f),   // KI-198: subido de 1,2 m; sigue apuntando a AimPoint
                    StandAt = new Vector3(-3.67f, 0f, -3.77f), Goal = ChallengeGoal.LampLit, AimPoint = new Vector3(-5.77f, 1.36f, -2.93f) },
                // Cristal (pedido de Tamara 2026-12-07): 2.ª pagina del mismo atril, con la receta real (sigilo + una columna abajo). Antes no
                // llegaba nunca porque la esquirla no es un ExpiringBody (la meta es CrystalBody). Va despues de la luz: la estacion sigue
                // llamandose archive.light (y su lampara, TutLamp_archive_light). El prisma del rincon destella si la esquirla le pasa cerca.
                new TutorialChallenge { Id = "archive.crystal", Offered = false,   // tanda 3 de PC2: 0/10, el sello sintetico compila como tierra; salida aprobada por Tamara (queda el cartel corregido)
                    Site = ArchiveSite, Sign = "Sign_Archive_1", Sigil = "crystal", SignId = "column", SignCount = 1,
                    Recipe = "crystal_shard", Guided = true,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-4.6f, 1.3f, -3.4f), Aim = new Vector3(-1.17f, 0.06f, 0.47f),
                    StandAt = new Vector3(-3.67f, 0f, -3.77f), Goal = ChallengeGoal.CrystalBody, AimPoint = new Vector3(-6.18f, 1.17f, -2.07f), PrismFlash = true },
                // Movimiento (KI-201: nicho girado -195°, a 50°): caja en (4.49, 4.66), plumas en (3.80, 5.23), canasta en (4.70, 5.59); el portal esta en el centro (KI-200).
                new TutorialChallenge { Id = "archive.levitate", Site = ArchiveSite, Sign = "Sign_Archive_2", Sigil = "wind-directs-air", SignId = "levitation", SignCount = 1,
                    Recipe = "updraft", Guided = true,
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(4.49f, 0.03f, 4.66f), Aim = up, StandAt = new Vector3(4.23f, 0f, 3.69f),
                    Goal = ChallengeGoal.TargetsLifted, Targets = ArchiveCrate, TargetMass = LightCrateMass, TargetOnCanvas = true },
                new TutorialChallenge { Id = "archive.disperse", Site = ArchiveSite, Sign = "Sign_Archive_2", Sigil = "wind-directs-air", SignId = "dispersion", SignCount = 2, SignAngle = 0f,
                    Guided = true,   // simetrico, como el cristal
                    // Tanda 3 de PC2: parado y apuntando a las plumas daba 0/10 aunque apuntaba bien. La dispersion simetrica no tiene chorro
                    // (Aim ~ 0): es un abanico EN EL PLANO del papel (MagicField.ApplyFan: solo empuja lo que esta a menos de 1,5 escalas de
                    // altura sobre el sello) y las plumas quedaban 1,7 m por delante. Ahora el papel va acostado en la alfombra, a 0,65 m de la
                    // pluma del medio, del lado de quien dibuja: el abanico las barre hacia la canasta.
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(3.34f, 0.03f, 4.78f), Aim = Vector3.up,
                    StandAt = new Vector3(2.69f, 0f, 4.15f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = ArchiveFeathers },
                new TutorialChallenge { Id = "archive.pull", Offered = false, Site = ArchiveSite, Sign = "Sign_Archive_2", Sigil = "wind-directs-air", SignId = "pull", SignCount = 3, SignAngle = 90f,
                    Recipe = "grasping_wind", Guided = true,
                    // Atril propio a ~1,1 m de la caja (desde el de las plumas quedaba a 1,6 m y 0,5 m de costado: no la movia).
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(3.49f, 0.8f, 4.14f), Aim = Vector3.forward,
                    StandAt = new Vector3(2.95f, 0f, 3.66f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = ArchiveCrate, TargetMass = LightCrateMass },
                // Forma (KI-201: nicho girado -181°, a 115°): arena centrada en (-2.79, 5.98), bloque rompible en (-3.20, 5.91) entre las estacas, atril en (-1.77, 3.80).
                new TutorialChallenge { Id = "archive.spike", Site = ArchiveSite, Sign = "Sign_Archive_3", Sigil = "earth", SignId = "column", SignCount = 1,
                    Recipe = "earth_spike", Guided = true,
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(-2.02f, 0.03f, 4.59f), Aim = up, StandAt = new Vector3(-1.11f, 0f, 4.92f),
                    Goal = ChallengeGoal.EarthBody },
                new TutorialChallenge { Id = "archive.crush", Site = ArchiveSite, Sign = "Sign_Archive_3", Sigil = "earth", SignId = "crush", SignCount = 1,
                    Guided = true,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-4.31f, 1.3f, 4.98f), Aim = new Vector3(1.12f, -1.0f, 0.93f),   // KI-170/KI-198: subido de 0,9 a 1,3 m; mismo punto de la estaca (y 0,3)
                    StandAt = new Vector3(-4.93f, 0f, 4.24f), Goal = ChallengeGoal.WallBroken, Targets = ArchiveStake },
                new TutorialChallenge { Id = "archive.region", Site = ArchiveSite, Sign = "Sign_Archive_3", Sigil = "earth", SignId = "region", SignCount = 1,
                    Guided = true,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-4.31f, 1.3f, 4.98f), Aim = new Vector3(1.12f, -1.0f, 0.93f),   // KI-170/KI-198: subido de 0,9 a 1,3 m; mismo punto de la estaca (y 0,3)
                    StandAt = new Vector3(-4.93f, 0f, 4.24f), Goal = ChallengeGoal.RockThrown },

                // ---- Runas (pedido de Tamara 2026-12-07): al costado de la demo de runas, frente a la tienda. El mismo sello en el papel y en
                // una runa: en el papel sale al cerrar el anillo; en la runa queda guardado y sale donde pega. Mesita con la runa a la izquierda.
                new TutorialChallenge { Id = "rune.paper", Site = RuneShopSite, Sign = "Sign_RuneLesson", Sigil = "earth", Guided = true,
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(-2.8f, 0.03f, -2.6f), Aim = up, StandAt = new Vector3(-2.8f, 0f, -3.6f),
                    Goal = ChallengeGoal.EarthBody, RuneLesson = true },

                // ---- Taller de piedra (grupo B, sin plantilla): muro al fondo en z 5,6, cajas en z 3,5-3,9. «Levitar» salio del cartel (0/10).
                new TutorialChallenge { Id = "earth.rock", Site = EarthSite, Sign = "Sign_EarthShop_1", Sigil = "earth",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(0f, 0.03f, 1.6f), Aim = up, StandAt = new Vector3(0f, 0f, 0.6f),
                    Goal = ChallengeGoal.EarthBody },
                new TutorialChallenge { Id = "earth.wall", Site = EarthSite, Sign = "Sign_EarthShop_2", Sigil = "earth", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "stone_wall",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(0f, 0.03f, 1.6f), Aim = up, StandAt = new Vector3(0f, 0f, 0.6f),
                    Goal = ChallengeGoal.EarthBody },
                new TutorialChallenge { Id = "earth.throw", Offered = false, Site = EarthSite, Sign = "Sign_EarthShop_3", Sigil = "earth", SignId = "region", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.2f, 1.1f, 2.2f), StandAt = new Vector3(0.2f, 0f, 1.2f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = EarthCrates },
                // Romper (info8): tierra + crush abajo (receta earth_crush). Papel parado a ~1,5 m del blanco; Aim = adelante: el harness
                // apunta al blanco. La roca se deshace (fisica: Shatter, y polvo con fisica-suelo2); el murito queda con un hueco (MeshBreaker).
                new TutorialChallenge { Id = "earth.pulverize", Site = EarthSite, Sign = "Sign_EarthShop_4", Sigil = "earth", SignId = "crush", SignCount = 1,
                    Recipe = "earth_crush",
                    // Tanda 11 (PC1: 0/2, emision a 37°): el atril apuntaba derecho porque el Build calculaba la mira antes de crear la roca.
                    // Mira explicita al centro de la roca (0,26 m del piso) y papel a 1 m: el crush alcanza ~1,7 m de frente.
                    // tutoext30: el golpe del crush (burst de 0,32 s, alcance 1,3 m, peso 0,4) no llegaba parado a 1,4 m (integridad 1,00): el
                    // papel va ACOSTADO a 60 cm de la roca (la piedrita ahora es «Piedra suelta», ver MapTutorialStations.LooseStonePath).
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(-2.5f, 0.03f, 3.4f), Aim = up,
                    StandAt = new Vector3(-2.5f, 0f, 2.4f),
                    Goal = ChallengeGoal.TargetsBroken, Targets = EarthRock },
                new TutorialChallenge { Id = "earth.crush", Site = EarthSite, Sign = "Sign_EarthShop_4", Sigil = "earth", SignId = "crush", SignCount = 1,
                    Recipe = "earth_crush",
                    // Tanda 11 (PC1: 1/2): mira explicita al centro del murito (0,57 m) y papel a 1 m (estaba a 1,4 m, apuntando derecho).
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(2.7f, 1.3f, 2.4f), Aim = new Vector3(0f, -0.73f, 1.0f),
                    StandAt = new Vector3(2.7f, 0f, 1.6f),
                    Goal = ChallengeGoal.WallBroken, Targets = EarthWallTarget },
                // Hundir el piso (info8-suelo, fisica-suelo2): el mismo sello acostado en el pasto hunde un crater en el suelo blando.
                new TutorialChallenge { Id = "earth.sink", Site = EarthSite, Sign = "Sign_EarthShop_4", Sigil = "earth", SignId = "crush", SignCount = 1,
                    Recipe = "earth_crush",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = EarthSinkAt, Aim = up, StandAt = EarthSinkStand,
                    Goal = ChallengeGoal.GroundSunk },

                // ---- Laboratorio del lago: pizarra fija (caballete orientable por ahora) que dispara hacia el lago (+Z), cajas en la orilla.
                // tutoext30 fase B (aprobado por Tamara): el laboratorio queda pegado a la orilla y el chorro lleva los barquitos (con farolito).
                // Papel parado al costado de la pizarra (la pizarra invertida sigue para practicar); apunta al barquito mas cercano.
                new TutorialChallenge { Id = "water.jet", Site = WaterSite, Sign = "Sign_WaterLab_2", Sigil = "water", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "water_jet",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(2.4f, 1.3f, 1.8f), StandAt = new Vector3(2.4f, 0f, 1.0f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = Boats, Wait = 6f },
                new TutorialChallenge { Id = "water.rain", Offered = false, Site = WaterSite, Sign = "Sign_WaterLab_3", Sigil = "water", SignId = "dispersion", SignCount = 2, SignAngle = 0f,
                    Recipe = "light_rain",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(1.4f, 1.1f, 0.3f), StandAt = new Vector3(1.4f, 0f, -0.7f),
                    Goal = ChallengeGoal.FireOut, Targets = LakeBarrel, Wait = 5f },

                // ---- Campo de fuego: estacas, muñeco y leña en z 4,2-4,9.
                new TutorialChallenge { Id = "fire.spark", Offered = false, Site = FireSite, Sign = "Sign_FireField_1", Sigil = "fire",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(0f, 0.03f, 1.2f), Aim = up, StandAt = new Vector3(0f, 0f, 0.2f),
                    Goal = ChallengeGoal.FireNear },
                new TutorialChallenge { Id = "fire.flame", Offered = false, Site = FireSite, Sign = "Sign_FireField_2", Sigil = "fire", SignId = "column", SignCount = 1,
                    Recipe = "small_flame",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-0.5f, 1.3f, 2.2f), StandAt = new Vector3(-0.5f, 0f, 1.2f),
                    Goal = ChallengeGoal.TargetsBurning, Targets = FireWoodpile, Wait = 5f },
                new TutorialChallenge { Id = "fire.embers", Site = FireSite, Sign = "Sign_FireField_2", Sigil = "fire", SignId = "dispersion", SignCount = 2, SignAngle = 0f,
                    Recipe = "fire_wall",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-0.5f, 1.3f, 2.2f), StandAt = new Vector3(-0.5f, 0f, 1.2f),
                    Goal = ChallengeGoal.TargetsBurning, Targets = FireTargets, Wait = 5f },

                // ---- Campo de viento: cajas livianas (0,5 kg) en z 2,4 / 4,2 y la C en la linea del aro (z 6,5). Aro: sale del cartel si no pasa.
                new TutorialChallenge { Id = "wind.gust", Site = WindSite, Sign = "Sign_WindField_1", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "gust",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.4f, 1.3f, 1.7f), StandAt = new Vector3(0.4f, 0f, 0.9f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindGustCrates, TargetMass = LightCrateMass },
                new TutorialChallenge { Id = "wind.fan", Offered = false, Site = WindSite, Sign = "Sign_WindField_2", Sigil = "wind-directs-air", SignId = "dispersion", SignCount = 1,
                    Recipe = "wind_breath",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.4f, 1.3f, 1.7f), StandAt = new Vector3(0.4f, 0f, 0.9f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindCrates, TargetMass = LightCrateMass },
                new TutorialChallenge { Id = "wind.hold", Site = WindSite, Sign = "Sign_WindField_2", Sigil = "wind-directs-air", SignId = "levitation", SignCount = 1,
                    Recipe = "updraft",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(-0.8f, 0.03f, 1.7f), Aim = up, StandAt = new Vector3(-0.8f, 0f, 0.7f),
                    Goal = ChallengeGoal.TargetsLifted, Targets = WindCrateA, TargetMass = LightCrateMass, TargetOnCanvas = true },
                new TutorialChallenge { Id = "wind.ring", Offered = false, Site = WindSite, Sign = "Sign_WindField_3", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "gust",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0f, 0.3f, 5.9f), StandAt = new Vector3(0f, 0f, 5.1f),
                    Goal = ChallengeGoal.TargetThroughRing, Targets = WindCrates, TargetMass = LightCrateMass, Wait = 5f },
                // tutoext30 fase B (Tamara: «todos tienen el mismo dibujo»): Viento que agarra (con farolito: traer las hojas del pasto) y tres
                // juguetes con otro dibujo cada uno. Posiciones locales al campo de viento (+Z hacia el aro), libres de los atriles de arriba.
                new TutorialChallenge { Id = "wind.pull", Site = WindSite, Sign = "Sign_WindField_2", Sigil = "wind-directs-air", SignId = "pull", SignCount = 3, SignAngle = 90f,
                    Recipe = "grasping_wind",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(3.0f, 1.3f, 2.5f), StandAt = new Vector3(3.0f, 0f, 3.3f),   // encima de las hojas (el pull alcanza ~1,7 m del sello)
                    // El pull solo atrae materia del mismo elemento (MagicField.ApplyIntake): las hojas del pasto del campo llevan el perfil «Hoja de viento».
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindGrassLeaves, Wait = 5f },
                new TutorialChallenge { Id = "toy.whirl", Toy = true, Site = WindSite, Sign = "Toy_Whirl", Sigil = "wind-directs-air", SignId = "column", SignCount = 3, SignAngle = 30f,
                    Recipe = "whirl", DrawFromRecipe = true, Hint = "Probá: <b>Remolino</b> cerca\nde las cajas: el aire gira\ny arrastra lo que agarra",
                    // Remolino y Muro (Vortex/Fan de MagicField) actuan alrededor del sello, a ~1 m y a poca altura: el papel va ACOSTADO junto a la caja.
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(-1.5f, 0.03f, 4.0f), Aim = up, StandAt = new Vector3(-1.5f, 0f, 3.1f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindCrateB, TargetMass = LightCrateMass, Wait = 5f },
                new TutorialChallenge { Id = "toy.breath", Toy = true, Site = WindSite, Sign = "Toy_Breath", Sigil = "wind-directs-air", SignId = "dispersion", SignCount = 1,
                    Recipe = "wind_breath", Hint = "Probá: <b>Aliento de viento</b>\nsobre la mesita: mueve\nlas plumas sin golpear",
                    AimLift = 55f,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(3.0f, 1.3f, -0.1f), StandAt = new Vector3(3.0f, 0f, -0.9f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindFeathers, Wait = 5f },
                new TutorialChallenge { Id = "toy.wall", Toy = true, Site = WindSite, Sign = "Toy_WindWall", Sigil = "wind-directs-air", SignId = "column", SignCount = 3, SignAngle = 60f,
                    Recipe = "wind_wall", DrawFromRecipe = true, Hint = "Probá: <b>Muro de viento</b>\nun frente ancho de aire\nque empuja sin girar",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(0.9f, 0.03f, 6.2f), Aim = up, StandAt = new Vector3(0.9f, 0f, 5.3f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindCrateC, TargetMass = LightCrateMass, Wait = 5f },
                // Juguetes de agua (fase B): atriles sobre la tarima del laboratorio, en el marco del sitio (+Z hacia el lago).
                new TutorialChallenge { Id = "toy.downpour", Toy = true, Site = WaterSite, Sign = "Toy_Downpour", Sigil = "water", SignId = "dispersion", SignCount = 3, SignAngle = 30f,
                    Recipe = "downpour", Hint = "Probá: <b>Aguacero</b> sobre\nel barril: lo empapa\ny apaga cualquier fuego",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(1.2f, 1.3f, 3.2f), StandAt = new Vector3(1.2f, 0f, 2.4f),   // medido: a 4,8 m del barril no lo apaga
                    Goal = ChallengeGoal.FireOut, Targets = LakeBarrel, Wait = 5f },
                new TutorialChallenge { Id = "toy.wave", Toy = true, Site = WaterSite, Sign = "Toy_Wave", Sigil = "water", SignId = "column", SignCount = 1, SignAngle = 180f,
                    Recipe = "wave", DrawFromRecipe = true, Hint = "Probá: <b>Ola</b> hacia los barquitos:\nempuja y se abre al\navanzar, como el mar",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-1.3f, 1.3f, 3.2f), StandAt = new Vector3(-1.3f, 0f, 2.4f),   // medido: a 3,8 m las cajas no se mueven
                    Goal = ChallengeGoal.TargetsMoved, Targets = Boats, Wait = 6f },

                // ---- Juguetes de fisica (Docs/TUTORIALCITOS_JUGUETES.md, aprobado por Tamara 2026-12-07): sin premio, lugares confirmados con fisica.
                // Puente colgante del arroyo (mundo): atril de costado en la orilla A, apuntando al centro del cruce (-50,95; -23,98).
                new TutorialChallenge { Id = "toy.bridge", Toy = true, Site = WorldSite, Sign = "Toy_Bridge", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "gust", Hint = "Probá: soplá el puente\ncon <b>Ráfaga</b>: se hamaca\nUna roca pesada lo corta",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-47.2f, 1.3f, -28.2f), Aim = new Vector3(-0.66f, -0.15f, 0.75f),
                    StandAt = new Vector3(-46.67f, 0f, -28.8f), Goal = ChallengeGoal.TargetsMoved, Targets = BridgePlanks, Wait = 5f },
                // Rampa de troncos del taller de piedra: el tronco baja por z 4,4 (x 8,6 → 5,2) y rueda hacia -x; papel acostado al costado.
                new TutorialChallenge { Id = "toy.chute", Toy = true, Site = EarthSite, Sign = "Toy_LogChute", Sigil = "earth", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "stone_wall", Hint = "Probá: un <b>Muro de piedra</b>\nen el camino del tronco\nLo frena o lo desvía",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(5.2f, 0.03f, 2.6f), Aim = up, StandAt = new Vector3(5.2f, 0f, 1.8f),
                    Goal = ChallengeGoal.EarthBody },
                // Fogata del campo de fuego: pozo en (0; -2), columna de aire caliente de 0,8 m, farolitos sobre la mesa (x 2,8..3,1, z -2,75..-3,12).
                new TutorialChallenge { Id = "toy.campfire", Toy = true, Site = FireSite, Sign = "Toy_Campfire", Sigil = "fire", SignId = "column", SignCount = 1,
                    Recipe = "small_flame", Hint = "Probá: prendé la leña\ncon <b>Llama pequeña</b>\nEl aire sube los farolitos",
                    AimLift = 55f,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(1.4f, 1.3f, -0.6f), StandAt = new Vector3(2.0f, 0f, 0.05f),
                    Goal = ChallengeGoal.TargetsBurning, Targets = CampfireLogs, Wait = 5f },
                // Barquitos (mundo): en la orilla, al costado del laboratorio del lago; los botes quedan hacia (-0,64; 0,77) desde el sitio.
                // tutoext30 fase B: el laboratorio se movio a la orilla, asi que el atril se define en SU marco (a la izquierda de la tarima; antes, coordenadas de mundo).
                new TutorialChallenge { Id = "toy.boats", Toy = true, Site = WaterSite, Sign = "Toy_Boats", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "gust", Hint = "Probá: soplá las velas\ncon <b>Ráfaga</b> o con\nun <b>Chorro de agua</b>",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-4.8f, 1.3f, 1.4f), StandAt = new Vector3(-4.8f, 0f, 0.6f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = Boats, Wait = 5f },
                // Aro que cuenta (campo de viento): de costado, fuera de la linea centro → aro; apunta al aro y empuja la caja C (0; 6,5).
                new TutorialChallenge { Id = "toy.ring", Toy = true, Site = WindSite, Sign = "Toy_RingCounter", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "gust", Hint = "Probá: pasá una caja\npor el aro con <b>Ráfaga</b>\nCada pasada suma una cuenta",
                    // tutoext30: de costado apuntaba al aro y la caja C quedaba a 2 m del eje (no se movia): ahora el papel esta detras de la caja C, en la linea del aro.
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0f, 1.3f, 3.5f), StandAt = new Vector3(0f, 0f, 2.7f),
                    Goal = ChallengeGoal.TargetThroughRing, Targets = WindCrateC, TargetMass = LightCrateMass, Wait = 5f },
                // Molino (campo de viento): rotor en (-4,2; 10,2) a ~3,1 m; el atril queda al costado, fuera de la linea centro → molino.
                new TutorialChallenge { Id = "toy.windmill", Toy = true, Site = WindSite, Sign = "Toy_Windmill", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Recipe = "gust", Hint = "Probá: soplá las palas\ncon <b>Ráfaga</b>: el molino\ngira y sube el balde",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-5.6f, 1.3f, 8.6f), Aim = new Vector3(1.4f, 1.8f, 1.6f),
                    StandAt = new Vector3(-6.13f, 0f, 8.0f), Goal = ChallengeGoal.TargetsLifted, Targets = MillBucket, Wait = 6f },
            };
        }

        /// <summary>
        /// Estacion (lienzo fijo del plan) a la que pertenece un ejercicio: los ejercicios del mismo sitio con el mismo lienzo (tipo y centro)
        /// son PAGINAS de un mismo lienzo. Devuelve el id del primero en el orden del catalogo; null para los lienzos fijos que ya existen.
        /// </summary>
        public static string StationOf(TutorialChallenge c)
        {
            if (c == null || !c.Offered || c.Canvas == ChallengeCanvas.Fixed) return null;
            foreach (var o in All)
                if (o.Offered && o.Site == c.Site && o.Canvas == c.Canvas && (o.CanvasAt - c.CanvasAt).sqrMagnitude < 1e-4f) return o.Id;
            return c.Id;
        }

        /// <summary>Ejercicios (paginas) de una estacion, en el orden del catalogo.</summary>
        public static List<TutorialChallenge> StationPages(string station)
        {
            var pages = new List<TutorialChallenge>();
            foreach (var c in All) if (StationOf(c) == station) pages.Add(c);
            return pages;
        }

        /// <summary>Estaciones (id del primer ejercicio de cada una), en el orden del catalogo.</summary>
        public static List<string> Stations()
        {
            var list = new List<string>();
            foreach (var c in All) { string s = StationOf(c); if (s != null && !list.Contains(s)) list.Add(s); }
            return list;
        }

        /// <summary>Nombre del lienzo de una estacion en la escena (lo arma MapTutorialStations; lo busca HarnessTutorials).</summary>
        public static string CanvasName(string station) => "TutCanvas_" + station.Replace('.', '_');

        /// <summary>
        /// Variaciones con que se prueba cada ejercicio: la ideal y las torpezas de una persona (de a una y combinadas).
        /// Con <paramref name="quick"/> solo la ideal y la combinada (para iterar rapido).
        /// </summary>
        public static List<ChallengeVariant> Variants(bool quick = false)
        {
            var ideal = new ChallengeVariant { Label = "ideal", SigilScale = 1f, SignLength = 1f, Seed = 1 };
            ChallengeVariant V(string label, int seed, System.Func<ChallengeVariant, ChallengeVariant> edit)
            {
                var v = ideal;
                v.Label = label;
                v.Seed = seed;
                return edit(v);
            }
            var combined = V("torpe (combinada)", 9, v => { v.Tremor = 0.03f; v.SigilScale = 0.85f; v.SignLength = 0.8f; v.YawDeg = 10f; v.PitchDeg = -8f; v.Offset = new Vector3(0.2f, -0.1f, 0f); return v; });
            if (quick) return new List<ChallengeVariant> { ideal, combined };
            return new List<ChallengeVariant>
            {
                ideal,
                V("temblor leve", 2, v => { v.Tremor = 0.02f; return v; }),
                V("temblor fuerte", 3, v => { v.Tremor = 0.045f; return v; }),
                V("glifos chicos", 4, v => { v.SigilScale = 0.7f; v.SignLength = 0.65f; return v; }),
                V("anillo con hueco", 5, v => { v.RingGapDeg = 20f; v.Informative = true; return v; }),
                V("girado 15 a la izq", 6, v => { v.YawDeg = -15f; return v; }),
                V("girado 15 a la der", 7, v => { v.YawDeg = 15f; return v; }),
                V("inclinado 15", 8, v => { v.PitchDeg = 15f; return v; }),
                V("corrido 30 cm", 10, v => { v.Offset = new Vector3(0.3f, 0f, 0f); return v; }),
                V("mas lejos 50 cm", 11, v => { v.Offset = new Vector3(0f, 0f, -0.5f); return v; }),
                combined,
            };
        }

        /// <summary>El ejercicio es sencillo si salen al menos <see cref="PassRate"/> de las variantes (y la ideal siempre).</summary>
        public static bool Easy(int passed, int total, bool idealPassed) => total > 0 && idealPassed && passed >= Mathf.CeilToInt(total * PassRate - 1e-4f);
    }
}
