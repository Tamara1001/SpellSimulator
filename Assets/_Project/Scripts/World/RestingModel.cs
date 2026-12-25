using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Dos mallas para una herramienta: la liviana mientras nadie la sostiene y la completa mientras alguien la tiene (auditoría de modelos:
    /// 43 plumas en reposo eran 47 mil triángulos). Se entera por <see cref="Holdable.AnyHeldChanged"/>, que ya cubre la mano, el movedor a
    /// distancia y a los otros jugadores en red: no toca el agarre ni manda nada. Sin Update. Lo arma ToolModels en el Build del mapa.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    public sealed class RestingModel : MonoBehaviour
    {
        [SerializeField, Tooltip("Malla liviana: nadie la sostiene.")] private Mesh resting;
        [SerializeField, Tooltip("Malla completa: en la mano de alguien.")] private Mesh inHand;

        public void Configure(Mesh restingMesh, Mesh inHandMesh)
        {
            resting = restingMesh;
            inHand = inHandMesh;
        }

        /// <summary>Un solo aviso para todas (no uno por pluma). Público para los tests: en el juego se llama solo al arrancar.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Listen()
        {
            Holdable.AnyHeldChanged -= OnHeldChanged;
            Holdable.AnyHeldChanged += OnHeldChanged;
        }

        private static void OnHeldChanged(Holdable holdable, int ownerId)
        {
            if (holdable != null && holdable.TryGetComponent(out RestingModel model)) model.Show(ownerId != Holdable.NoOwner);
        }

        /// <summary>Pone la malla que corresponde, también en los cascos del contorno (hijos que copian la malla del objeto). Sin allocations.</summary>
        private void Show(bool held)
        {
            Mesh next = held ? inHand : resting;
            if (next == null || !TryGetComponent(out MeshFilter filter) || filter.sharedMesh == next) return;
            Mesh previous = filter.sharedMesh;
            filter.sharedMesh = next;
            for (int i = 0; i < transform.childCount; i++)
            {
                if (!transform.GetChild(i).TryGetComponent(out MeshFilter hull) || hull.sharedMesh != previous) continue;
                hull.sharedMesh = next;
                if (hull.TryGetComponent(out MeshRenderer hullRenderer)) OutlineHighlight.SetHullBounds(hullRenderer, next);
            }
        }
    }
}
