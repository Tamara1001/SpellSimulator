using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Casting;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Crea las placas de las lentes de tinta (lentes22: <see cref="InkLensCanvasReadout"/> e <see cref="InkLensObjectReadout"/>) en cada
    /// escena con <see cref="SpellCaster"/>, sin tocar escenas ni prefabs. Se crean al cargar la escena (no al ponerse las lentes) para
    /// que la placa de lienzo ya tenga la ultima lectura cuando el jugador se las pone; con las lentes sacadas no hacen nada.
    /// </summary>
    public static class InkLensBootstrap
    {
        private const string ObjectName = "InkLensReadouts";
        private static GameObject instance;
        private static bool subscribed;

        /// <summary>Las placas de la escena actual (null si no hay SpellCaster). Para pruebas.</summary>
        public static GameObject Instance => instance;

        // Con Enter Play Mode sin recarga de dominio la suscripcion y la instancia sobrevivirian entre sesiones de Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            if (subscribed) SceneManager.sceneLoaded -= OnSceneLoaded;
            subscribed = false;
            instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!subscribed) { SceneManager.sceneLoaded += OnSceneLoaded; subscribed = true; }
            Ensure();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure();

        /// <summary>Crea las placas si hace falta y todavia no estan.</summary>
        public static void Ensure()
        {
            if (instance != null) return;
            if (Object.FindFirstObjectByType<SpellCaster>() == null) return;
            instance = new GameObject(ObjectName);
            instance.AddComponent<InkLensCanvasReadout>();
            instance.AddComponent<InkLensObjectReadout>();
        }
    }
}
