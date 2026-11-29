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
        public ChallengeCanvas Canvas;
        /// <summary>Nombre del lienzo fijo (solo con <see cref="ChallengeCanvas.Fixed"/>).</summary>
        public string FixedCanvas;
        /// <summary>Caballete movible que sostiene ese lienzo (o null): quien dibuja lo gira hacia el blanco antes de dibujar.</summary>
        public string Easel;
        /// <summary>Centro del papel (local al sitio; Y sobre el suelo).</summary>
        public Vector3 CanvasAt;
        /// <summary>Hacia donde tiene que salir el hechizo (local al sitio). Para un papel acostado, hacia arriba.</summary>
        public Vector3 Aim = Vector3.forward;
        /// <summary>Donde se para el jugador (local al sitio; Y sobre el suelo).</summary>
        public Vector3 StandAt;
        public ChallengeGoal Goal;
        /// <summary>Nombres de los objetos de la escena que sirven de blanco (cajas, muñecos, leña).</summary>
        public string[] Targets = new string[0];
        /// <summary>Segundos que se espera el resultado despues de lanzar.</summary>
        public float Wait = 4f;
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
    /// Catalogo de ejercicios de los carteles de los campos (tierra, agua, fuego, viento) y las variaciones con que se prueban en masa
    /// (HarnessTutorials). Es data: si cambia un cartel o un sitio, se cambia aca. La torre-tutorial la cubre el harness con su geometria.
    /// </summary>
    public static class TutorialChallenges
    {
        /// <summary>Fraccion de variantes que tienen que salir para considerar el ejercicio «sencillo de completar».</summary>
        public const float PassRate = 0.8f;

        /// <summary>Desplazamiento minimo (m) de un blanco para contar como «movido».</summary>
        public const float MoveThreshold = 0.4f;

        /// <summary>Altura minima (m) sobre su punto de partida para contar como «elevado».</summary>
        public const float LiftThreshold = 0.35f;

        public const string EarthSite = "Struct_EarthWorkshop", WaterSite = "Struct_WaterLab", FireSite = "Struct_FireField", WindSite = "Struct_WindField";

        private static readonly string[] EarthCrates = { "EarthCrate_A", "EarthCrate_B", "EarthCrate_C" };
        private static readonly string[] LakeTargets = { "LabCrate_A", "LabCrate_B", "LabBarrel" };
        private static readonly string[] FireTargets = { "FireTarget_Stakes_FireField", "FireTarget_Dummy_FireField", "FireTarget_Woodpile_FireField" };
        private static readonly string[] WindCrates = { "WindField_Crate_A", "WindField_Crate_B", "WindField_Crate_C" };

        private static List<TutorialChallenge> all;

        /// <summary>Todos los ejercicios, en el orden de los carteles.</summary>
        public static IReadOnlyList<TutorialChallenge> All => all ??= Build();

        private static List<TutorialChallenge> Build()
        {
            var up = Vector3.up;
            return new List<TutorialChallenge>
            {
                // ---- Taller de piedra (MapStructures.EarthWorkshop): muro al fondo en z 5,6, cajas en z 3,5-3,9.
                new TutorialChallenge { Id = "earth.rock", Site = EarthSite, Sign = "Sign_EarthShop_1", Sigil = "earth",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(0f, 0.03f, 1.6f), Aim = up, StandAt = new Vector3(0f, 0f, 0.6f),
                    Goal = ChallengeGoal.EarthBody },
                new TutorialChallenge { Id = "earth.wall", Site = EarthSite, Sign = "Sign_EarthShop_2", Sigil = "earth", SignId = "column", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(0f, 0.03f, 1.6f), Aim = up, StandAt = new Vector3(0f, 0f, 0.6f),
                    Goal = ChallengeGoal.EarthBody },
                new TutorialChallenge { Id = "earth.throw", Site = EarthSite, Sign = "Sign_EarthShop_3", Sigil = "earth", SignId = "region", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.2f, 1.1f, 2.2f), StandAt = new Vector3(0.2f, 0f, 1.2f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = EarthCrates },
                new TutorialChallenge { Id = "earth.levitate", Site = EarthSite, Sign = "Sign_EarthShop_3", Sigil = "earth", SignId = "levitation", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0f, 1.2f, 1.2f), StandAt = new Vector3(0f, 0f, 0.2f),
                    Goal = ChallengeGoal.RockFloats },
                new TutorialChallenge { Id = "earth.crush", Site = EarthSite, Sign = "Sign_EarthShop_4", Sigil = "earth", SignId = "crush", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-2.1f, 1.2f, 3.8f), StandAt = new Vector3(-2.1f, 0f, 2.8f),
                    Goal = ChallengeGoal.WallBroken },

                // ---- Laboratorio del lago (MapStructures.WaterLab): pizarra fija que dispara hacia el lago (+Z), cajas en la orilla.
                new TutorialChallenge { Id = "water.column", Site = WaterSite, Sign = "Sign_WaterLab_2", Sigil = "water", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Canvas = ChallengeCanvas.Fixed, FixedCanvas = "Slate_WaterLab", Easel = "Easel_WaterLab", StandAt = new Vector3(0f, 0f, -1.0f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = LakeTargets },
                new TutorialChallenge { Id = "water.column-lake", Site = WaterSite, Sign = "Sign_WaterLab_2", Sigil = "water", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Canvas = ChallengeCanvas.Fixed, FixedCanvas = "Slate_WaterLab", Easel = "Easel_WaterLab", StandAt = new Vector3(0f, 0f, -1.0f),
                    Goal = ChallengeGoal.TargetsInWater, Targets = LakeTargets, Wait = 6f },
                new TutorialChallenge { Id = "water.dispersion", Site = WaterSite, Sign = "Sign_WaterLab_3", Sigil = "water", SignId = "dispersion", SignCount = 2, SignAngle = 0f,
                    Canvas = ChallengeCanvas.Fixed, FixedCanvas = "Slate_WaterLab", Easel = "Easel_WaterLab", StandAt = new Vector3(0f, 0f, -1.0f),
                    Goal = ChallengeGoal.TargetsInWater, Targets = LakeTargets, Wait = 6f },

                // ---- Campo de fuego (MapStructures.FireField): estacas, muñeco y leña en z 4,2-4,9.
                new TutorialChallenge { Id = "fire.ring", Site = FireSite, Sign = "Sign_FireField_1", Sigil = "fire",
                    Canvas = ChallengeCanvas.PaperFlat, CanvasAt = new Vector3(0f, 0.03f, 1.2f), Aim = up, StandAt = new Vector3(0f, 0f, 0.2f),
                    Goal = ChallengeGoal.FireNear },
                new TutorialChallenge { Id = "fire.column", Site = FireSite, Sign = "Sign_FireField_2", Sigil = "fire", SignId = "column", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-0.5f, 1.2f, 2.2f), StandAt = new Vector3(-0.5f, 0f, 1.2f),
                    Goal = ChallengeGoal.TargetsBurning, Targets = FireTargets, Wait = 5f },
                new TutorialChallenge { Id = "fire.dispersion", Site = FireSite, Sign = "Sign_FireField_2", Sigil = "fire", SignId = "dispersion", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(-0.5f, 1.2f, 2.2f), StandAt = new Vector3(-0.5f, 0f, 1.2f),
                    Goal = ChallengeGoal.TargetsBurning, Targets = FireTargets, Wait = 5f },

                // ---- Campo de viento (MapStructures.WindField): aro a 9 m (clavado en el pasto), cajas de 1,5 kg en z 2,4 / 4,2 y la C en la linea del aro (z 6,5).
                // Quien dibuja se acerca a la caja: el sello solo es un soplido corto y la levitacion sostiene lo que esta a medio metro del papel.
                new TutorialChallenge { Id = "wind.basic", Site = WindSite, Sign = "Sign_WindField_1", Sigil = "wind-directs-air",
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.4f, 0.6f, 1.7f), StandAt = new Vector3(0.4f, 0f, 0.9f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindCrates },
                new TutorialChallenge { Id = "wind.column", Site = WindSite, Sign = "Sign_WindField_2", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.4f, 0.6f, 1.7f), StandAt = new Vector3(0.4f, 0f, 0.9f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindCrates },
                new TutorialChallenge { Id = "wind.dispersion", Site = WindSite, Sign = "Sign_WindField_2", Sigil = "wind-directs-air", SignId = "dispersion", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.4f, 0.6f, 1.7f), StandAt = new Vector3(0.4f, 0f, 0.9f),
                    Goal = ChallengeGoal.TargetsMoved, Targets = WindCrates },
                new TutorialChallenge { Id = "wind.levitation", Site = WindSite, Sign = "Sign_WindField_2", Sigil = "wind-directs-air", SignId = "levitation", SignCount = 1,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0.4f, 0.6f, 2.0f), StandAt = new Vector3(0.4f, 0f, 1.2f),
                    Goal = ChallengeGoal.TargetsLifted, Targets = WindCrates },
                new TutorialChallenge { Id = "wind.ring", Site = WindSite, Sign = "Sign_WindField_3", Sigil = "wind-directs-air", SignId = "column", SignCount = 2, SignAngle = 0f,
                    Canvas = ChallengeCanvas.PaperUpright, CanvasAt = new Vector3(0f, 0.3f, 5.9f), StandAt = new Vector3(0f, 0f, 5.1f),
                    Goal = ChallengeGoal.TargetThroughRing, Targets = WindCrates, Wait = 5f },
            };
        }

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
