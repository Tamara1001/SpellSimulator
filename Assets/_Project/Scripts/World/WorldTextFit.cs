using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpellSimulator.World
{
    /// <summary>
    /// Achica la letra de los textos 3D de tamaño fijo hasta que entren en su rectángulo (<see cref="TextFitMath"/>). Los del laboratorio y
    /// los mapas usan Truncate: si el renglón no entra de alto, TMP borra el texto entero; si no entra de ancho, le come las últimas letras.
    /// Al cargar la escena repasa todos los que ya están (vale también para escenas armadas antes de este arreglo); el que cambia un texto
    /// en el juego llama a <see cref="Fit"/> después de escribirlo, nunca por cuadro. Los que tienen auto-size de TMP no se tocan.
    /// </summary>
    public static class WorldTextFit
    {
        /// <summary>Alto «sin límite» al medir (m).</summary>
        private const float Unbounded = 1000f;
        private const int MaxWrapSteps = 24;

        /// <summary>Letra de diseño de cada texto (por instancia): la que recupera cuando le toca un texto más corto.</summary>
        private static readonly Dictionary<int, float> Design = new Dictionary<int, float>(320);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Design.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TextMeshPro[] labels = Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < labels.Length; i++)
                if (labels[i].overflowMode == TextOverflowModes.Truncate) Fit(labels[i]);
        }

        /// <summary>Deja <paramref name="label"/> con la letra más grande (hasta la de diseño) con la que su texto actual entra. Llamar al cambiar el texto.</summary>
        public static void Fit(TMP_Text label)
        {
            if (label == null || label.enableAutoSizing || label.font == null || !label.isActiveAndEnabled) return;
            Vector2 box = label.rectTransform.rect.size;
            if (box.x <= 0f || box.y <= 0f) return;

            int id = label.GetInstanceID();
            if (!Design.TryGetValue(id, out float design)) Design[id] = design = label.fontSize;
            label.fontSize = design;
            Vector2 text = label.GetPreferredValues(box.x, Unbounded);
            if (label.textWrappingMode != TextWrappingModes.Normal)
            {
                label.fontSize = TextFitMath.FitSize(design, text, box);
                return;
            }
            float min = TextFitMath.MinSize(design), size = design;
            for (int i = 0; i < MaxWrapSteps && size > min && !TextFitMath.Fits(text, box, true); i++)
            {
                size = Mathf.Max(min, size * TextFitMath.WrapStep);
                label.fontSize = size;
                text = label.GetPreferredValues(box.x, Unbounded);
            }
        }
    }
}
