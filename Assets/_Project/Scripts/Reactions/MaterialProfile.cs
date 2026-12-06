using UnityEngine;
using SpellSimulator.Compiler;

namespace SpellSimulator.Reactions
{
    /// <summary>Material de un objeto reactivo (madera, papel, piedra, tela...). Ver SYSTEMS_DESIGN 5.</summary>
    [CreateAssetMenu(menuName = "SpellSimulator/Material Profile", fileName = "Material")]
    public class MaterialProfile : ScriptableObject
    {
        public string displayName = "Madera";
        public MaterialParams parameters = MaterialParams.Wood;
        [Tooltip("Elemento de la materia (piedra = Earth). Lo atrae el pull de ese elemento. None = ninguno.")]
        public ElementType element = ElementType.None;
        [Tooltip("Flotabilidad en el agua (densidad del agua / densidad del material): > 1 flota, < 1 se hunde.")]
        public float buoyancy = 1.6f;

        [Header("Aspecto")]
        [Tooltip("Color al carbonizarse por completo.")]
        public Color charColor = new Color(0.08f, 0.06f, 0.05f);
        [Tooltip("Cuanto oscurece el agua (0-1).")]
        [Range(0f, 1f)] public float wetDarkening = 0.35f;

        [Header("Respuesta fisica por elemento (FISICAS_PLAN F1)")]
        [Tooltip("Cuanto lo hace rodar el viento (0 = no gira; 1 = normal; los livianos giran mas).")]
        [Range(0f, 2f)] public float windTorque = 1f;
        [Tooltip("Arbol/arbusto: suelta hojas cuando le pega el viento.")]
        public bool windShedsLeaves;
        [Tooltip("Al romperse o golpearse tras quemarse suelta polvo/ceniza (piedra y madera quemada).")]
        public bool dustWhenBurntAndHit = true;
        [Tooltip("Al quemarse el frente avanza desde el punto de impacto (shader StylizedLit) en vez de oscurecer todo junto.")]
        public bool progressiveBurn = true;
        [Tooltip("Color de las brasas del borde que avanza al quemarse.")]
        public Color emberColor = new Color(1f, 0.45f, 0.1f);

        [Header("Fractura")]
        [Tooltip("Fragmentos por eje al romperse (2 = 8 pedazos).")]
        [Range(1, 4)] public int fragmentsPerAxis = 2;
    }
}
