using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Learning
{
    /// <summary>Cuándo se cierra el vestidor del espejo al alejarse (lógica pura; tests: MirrorWardrobeMathTests).</summary>
    public static class MirrorWardrobeMath
    {
        /// <summary>Cuánto (m) hay que alejarse del espejo, desde donde se abrió, para que se cierre.</summary>
        public const float WalkAwayMargin = 1.5f;

        /// <summary>Distancia mínima (m) al espejo para cerrar: abierto de muy cerca, igual hace falta pasar de acá.</summary>
        public const float MinCloseDistance = 3f;

        /// <summary>
        /// ¿Se alejó? <paramref name="distance"/> y <paramref name="distanceAtOpen"/> son distancias horizontales de los ojos a la
        /// superficie del espejo, ahora y al abrir. En VR se abre desde hasta 8 m: por eso cuenta desde donde se abrió.
        /// </summary>
        public static bool WalkedAway(float distance, float distanceAtOpen) =>
            distance > Math.Max(distanceAtOpen + WalkAwayMargin, MinCloseDistance);
    }

    /// <summary>
    /// Vestidor (Tamara, 2026-12-07): E (PC) o el gatillo apuntando (VR) sobre un espejo WHA abre el grimorio en la pagina
    /// Personalizar, al costado, para verse en el reflejo mientras se cambia la apariencia (una sola para todos los modos,
    /// guardada por <c>AvatarAppearance</c>). Se pega solo, al cargar cada escena, al objeto con colision de cada espejo con
    /// reflejo (<see cref="PlanarMirror"/>; la raiz que arma <c>WhaMirror.Place</c>): no toca la escena ni necesita Build.
    /// <para>espejo20: se cierra con E (o el gatillo) otra vez sobre el espejo, con Esc (lo hace el grimorio), con B en VR y al
    /// alejarse del espejo (<see cref="MirrorWardrobeMath"/>). Mientras está abierto, B es del vestidor: no suelta lo que hay en la mano.</para>
    /// </summary>
    public sealed class MirrorWardrobe : MonoBehaviour, IPressable
    {
        public const string Prompt = "Cambiar apariencia";
        public const string ClosePrompt = "Cerrar apariencia";

        private Collider body;
        private PlayerInputReader input;
        private float distanceAtOpen;

        /// <summary>El vestidor abierto en este espejo (el libro en Personalizar, abierto desde acá).</summary>
        private bool IsOpenHere
        {
            get
            {
                Grimoire book = Grimoire.Instance;
                return enabled && book != null && book.IsOpen && book.CurrentScreen == GrimoireScreen.Character;
            }
        }

        public string GetPressPrompt() => IsOpenHere ? ClosePrompt : Prompt;

        public void Press()
        {
            Grimoire book = Grimoire.Instance;
            if (book == null) return;
            if (IsOpenHere)
            {
                book.Close();
                return;
            }
            book.OpenCharacter();
            if (!book.IsOpen) return;
            if (body == null) body = GetComponent<Collider>();
            if (input == null) input = FindFirstObjectByType<PlayerInputReader>();
            distanceAtOpen = EyeDistance();
            if (input != null) input.VrReleaseClaimed = true;
            enabled = true;
        }

        private void Awake() => enabled = false;

        /// <summary>Solo corre con el vestidor abierto desde este espejo.</summary>
        private void Update()
        {
            if (!IsOpenHere) { Release(); return; }
            bool back = PlatformDetector.IsVR && input != null && input.VrBackPressed;
            if (back || MirrorWardrobeMath.WalkedAway(EyeDistance(), distanceAtOpen))
            {
                Grimoire.Instance.Close();
                Release();
            }
        }

        private void OnDisable()
        {
            if (input != null) input.VrReleaseClaimed = false;
        }

        private void Release()
        {
            if (input != null) input.VrReleaseClaimed = false;
            enabled = false;
        }

        /// <summary>Distancia horizontal de los ojos a la superficie del espejo (0 sin cámara).</summary>
        private float EyeDistance()
        {
            Camera cam = Camera.main;
            if (cam == null) return 0f;
            Vector3 eye = cam.transform.position;
            Vector3 closest = body != null ? body.ClosestPoint(eye) : transform.position;
            Vector3 flat = eye - closest;
            flat.y = 0f;
            return flat.magnitude;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AttachAll();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AttachAll();

        /// <summary>Pega el vestidor a cada espejo que todavia no lo tiene. Devuelve cuantos espejos hay con vestidor.</summary>
        public static int AttachAll()
        {
            int count = 0;
            foreach (var mirror in FindObjectsByType<PlanarMirror>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Collider body = mirror.GetComponentInParent<Collider>();
                if (body == null) continue;
                if (body.GetComponent<MirrorWardrobe>() == null) body.gameObject.AddComponent<MirrorWardrobe>();
                count++;
            }
            return count;
        }
    }
}
