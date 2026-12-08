using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Interfaces;
using SpellSimulator.World;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Vestidor (Tamara, 2026-12-07): E (PC) o el gatillo apuntando (VR) sobre un espejo WHA abre el grimorio en la pagina
    /// Personalizar, al costado, para verse en el reflejo mientras se cambia la apariencia (una sola para todos los modos,
    /// guardada por <c>AvatarAppearance</c>). Se pega solo, al cargar cada escena, al objeto con colision de cada espejo con
    /// reflejo (<see cref="PlanarMirror"/>; la raiz que arma <c>WhaMirror.Place</c>): no toca la escena ni necesita Build.
    /// </summary>
    public sealed class MirrorWardrobe : MonoBehaviour, IPressable
    {
        public const string Prompt = "Cambiar apariencia";

        public string GetPressPrompt() => Prompt;

        public void Press()
        {
            if (Grimoire.Instance != null) Grimoire.Instance.OpenCharacter();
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
