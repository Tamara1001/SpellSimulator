using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Fundido al desmayarse (ui25-vr C7). En PC lo hace el HUD (un velo negro a pantalla completa); en VR el HUD es un panel
    /// flotante, así que el velo va pegado a la cámara: un cuadro negro a 15 cm, sobre todo lo demás. Nunca llega a negro total
    /// (<see cref="FaintFadeMath.VrMaxAlpha"/>): en el visor un negro completo desorienta. Se crea la primera vez; sin allocations
    /// por cuadro.
    /// </summary>
    public static class VrFaintVeil
    {
        private const float Distance = 0.15f, Size = 1.2f;
        private static Transform quad;
        private static Material material;
        private static float shown = -1f;

        /// <summary>Opacidad del velo (0 lo oculta).</summary>
        public static void SetAlpha(float alpha)
        {
            alpha = Mathf.Clamp01(alpha);
            if (alpha <= 0f)
            {
                if (quad != null && quad.gameObject.activeSelf) quad.gameObject.SetActive(false);
                shown = 0f;
                return;
            }
            Camera cam = Camera.main;
            if (cam == null) return;
            if (quad == null) Build();
            if (quad.parent != cam.transform)
            {
                quad.SetParent(cam.transform, false);
                quad.localPosition = new Vector3(0f, 0f, Distance);
                quad.localRotation = Quaternion.identity;
                quad.localScale = new Vector3(Size, Size, 1f);
            }
            if (!quad.gameObject.activeSelf) quad.gameObject.SetActive(true);
            if (Mathf.Abs(alpha - shown) < 0.005f) return;
            shown = alpha;
            material.color = new Color(0.02f, 0.01f, 0.02f, alpha);
        }

        private static void Build()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "VrFaintVeil";
            Object.Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            // Encima de los paneles y tarjetas de VR (cola 4000-4001): el velo tapa todo.
            material = new Material(Shader.Find("Sprites/Default")) { renderQueue = 4500, color = Color.clear };
            r.sharedMaterial = material;
            quad = go.transform;
            go.SetActive(false);
        }
    }

    /// <summary>Opacidad del desmayo en el tiempo (ui25-vr C7; la usan el velo de PC y el de VR). Puro, con test EditMode.</summary>
    public static class FaintFadeMath
    {
        /// <summary>Tope del velo en VR.</summary>
        public const float VrMaxAlpha = 0.85f;

        /// <summary>Lleno <paramref name="hold"/> s, después se aclara en <paramref name="fade"/> s; 0 antes de empezar y al terminar.</summary>
        public static float Alpha(float t, float hold, float fade, float max = 1f)
        {
            if (t < 0f || t >= hold + fade) return 0f;
            if (t < hold) return max;
            return fade <= 0f ? 0f : max * (1f - (t - hold) / fade);
        }

        /// <summary>True mientras dura.</summary>
        public static bool Active(float t, float hold, float fade) => t >= 0f && t < hold + fade;
    }
}
