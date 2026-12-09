using System;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Opciones del jugador que viven entre sesiones (PlayerPrefs). Mano principal: la que lleva lo de la barra de objetos
    /// (lapiz, goma, estampas). Lo agarrado con E (la mano secundaria) se arrastra en el mundo.
    /// </summary>
    public static class PlayerSettings
    {
        private const string MainHandKey = "mainHandRight";
        private const string SensitivityKey = "lookSensitivity";
        private const string InvertYKey = "invertY";
        private const string SmoothTurnKey = "vrSmoothTurn";
        private const string BooksInHandKey = "vrBooksInHand";
        private const string FieldOfViewKey = "pcFieldOfView";
        private const string BeltPostureKey = "vrBeltPosture", BeltDropKey = "vrBeltDrop", BeltReachKey = "vrBeltReach";

        /// <summary>[PC] Campo de vision (grados verticales): 65 por defecto (antes 60, tanda menu19), de 60 a 100 de a 5.</summary>
        public const float FovDefault = 65f;
        public const float FovMin = 60f;
        public const float FovMax = 100f;
        public const float FovStep = 5f;

        /// <summary>Cualquier opcion cambio (el interactor y la HUD lo escuchan).</summary>
        public static event Action Changed;

        private static int mainHandRight = -1;
        private static float sensitivity = -1f;
        private static int invertY = -1;
        private static int smoothTurn = -1;
        private static int booksInHand = -1;
        private static float fieldOfView = -1f;
        private static int beltPosture = -1;
        private static float beltDrop = -1f, beltReach = -1f;

        /// <summary>
        /// [VR] Postura del cinturón (cinturon21): De pie (por defecto), Sentada o A medida (lo que dejó «Cinturón aquí»). Ajustes →
        /// Controles la cambia; calibrar la pone en A medida.
        /// </summary>
        public static VrBeltMath.Posture VrBeltPosture
        {
            get
            {
                if (beltPosture < 0) beltPosture = Mathf.Clamp(PlayerPrefs.GetInt(BeltPostureKey, 0), 0, 2);
                if (beltPosture == (int)VrBeltMath.Posture.Custom && !HasVrBeltCustom) return VrBeltMath.Posture.Standing;
                return (VrBeltMath.Posture)beltPosture;
            }
            set
            {
                beltPosture = (int)value;
                PlayerPrefs.SetInt(BeltPostureKey, beltPosture);
                Changed?.Invoke();
            }
        }

        /// <summary>[VR] Calibración guardada: distancia de los ojos a la cintura (m); 0 si nunca se calibró.</summary>
        public static float VrBeltDrop
        {
            get { if (beltDrop < 0f) beltDrop = PlayerPrefs.GetFloat(BeltDropKey, 0f); return beltDrop; }
        }

        /// <summary>[VR] Calibración guardada: radio del cinturón (m); 0 si nunca se calibró.</summary>
        public static float VrBeltReach
        {
            get { if (beltReach < 0f) beltReach = PlayerPrefs.GetFloat(BeltReachKey, 0f); return beltReach; }
        }

        /// <summary>[VR] True si alguna vez se usó «Cinturón aquí».</summary>
        public static bool HasVrBeltCustom => VrBeltDrop > 0f && VrBeltReach > 0f;

        /// <summary>[VR] Guarda la calibración de «Cinturón aquí» y pasa a la postura A medida.</summary>
        public static void SetVrBeltCustom(float drop, float reach)
        {
            beltDrop = drop;
            beltReach = reach;
            PlayerPrefs.SetFloat(BeltDropKey, drop);
            PlayerPrefs.SetFloat(BeltReachKey, reach);
            VrBeltPosture = VrBeltMath.Posture.Custom; // guarda y avisa
        }

        /// <summary>Siguiente postura del menú: De pie → Sentada → A medida (solo si hay calibración) → De pie.</summary>
        public static VrBeltMath.Posture NextVrBeltPosture(VrBeltMath.Posture current, bool hasCustom)
        {
            switch (current)
            {
                case VrBeltMath.Posture.Standing: return VrBeltMath.Posture.Seated;
                case VrBeltMath.Posture.Seated: return hasCustom ? VrBeltMath.Posture.Custom : VrBeltMath.Posture.Standing;
                default: return VrBeltMath.Posture.Standing;
            }
        }

        /// <summary>Nombre de la postura para el menú.</summary>
        public static string VrBeltPostureLabel(VrBeltMath.Posture posture)
            => posture == VrBeltMath.Posture.Seated ? "Sentada" : posture == VrBeltMath.Posture.Custom ? "A medida" : "De pie";

        /// <summary>
        /// [PC] Campo de vision de la camara (Ajustes → Video). En VR no se usa: el campo de vision lo fija el visor.
        /// </summary>
        public static float FieldOfView
        {
            get
            {
                if (fieldOfView < 0f) fieldOfView = Mathf.Clamp(PlayerPrefs.GetFloat(FieldOfViewKey, FovDefault), FovMin, FovMax);
                return fieldOfView;
            }
            set
            {
                fieldOfView = Mathf.Clamp(value, FovMin, FovMax);
                PlayerPrefs.SetFloat(FieldOfViewKey, fieldOfView);
                Changed?.Invoke();
            }
        }

        /// <summary>Un paso del campo de vision (dir -1 / +1), redondeado a multiplos de <see cref="FovStep"/> y dentro del rango.</summary>
        public static float StepFov(float current, int dir)
            => Mathf.Clamp(Mathf.Round(current / FovStep) * FovStep + Math.Sign(dir) * FovStep, FovMin, FovMax);

        /// <summary>[VR] True (por defecto) = agarrar un libro lo abre en la mano como libro 3D; false = en el panel del lector.</summary>
        public static bool VrBooksInHand
        {
            get
            {
                if (booksInHand < 0) booksInHand = PlayerPrefs.GetInt(BooksInHandKey, 1);
                return booksInHand == 1;
            }
            set
            {
                booksInHand = value ? 1 : 0;
                PlayerPrefs.SetInt(BooksInHandKey, booksInHand);
                Changed?.Invoke();
            }
        }

        /// <summary>[VR] True = giro suave con el stick derecho; false (por defecto) = giro a saltos de 45 grados.</summary>
        public static bool VrSmoothTurn
        {
            get
            {
                if (smoothTurn < 0) smoothTurn = PlayerPrefs.GetInt(SmoothTurnKey, 0);
                return smoothTurn == 1;
            }
            set
            {
                smoothTurn = value ? 1 : 0;
                PlayerPrefs.SetInt(SmoothTurnKey, smoothTurn);
                Changed?.Invoke();
            }
        }

        /// <summary>True si la mano principal es la derecha (por defecto).</summary>
        public static bool MainHandRight
        {
            get
            {
                if (mainHandRight < 0) mainHandRight = PlayerPrefs.GetInt(MainHandKey, 1);
                return mainHandRight == 1;
            }
            set
            {
                mainHandRight = value ? 1 : 0;
                PlayerPrefs.SetInt(MainHandKey, mainHandRight);
                Changed?.Invoke();
            }
        }

        /// <summary>Multiplicador de la sensibilidad del mouse (0.3 a 2.5).</summary>
        public static float LookSensitivity
        {
            get
            {
                if (sensitivity < 0f) sensitivity = PlayerPrefs.GetFloat(SensitivityKey, 1f);
                return sensitivity;
            }
            set
            {
                sensitivity = Mathf.Clamp(value, 0.3f, 2.5f);
                PlayerPrefs.SetFloat(SensitivityKey, sensitivity);
                Changed?.Invoke();
            }
        }

        public static bool InvertY
        {
            get
            {
                if (invertY < 0) invertY = PlayerPrefs.GetInt(InvertYKey, 0);
                return invertY == 1;
            }
            set
            {
                invertY = value ? 1 : 0;
                PlayerPrefs.SetInt(InvertYKey, invertY);
                Changed?.Invoke();
            }
        }
    }
}
