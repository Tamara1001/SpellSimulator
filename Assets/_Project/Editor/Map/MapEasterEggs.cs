using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Easter eggs de Witch Hat Atelier (Docs/WHA_MODELOS.md: pluma de Coco, varita de tinta y libro ilustrado). Decisión de Tamara
    /// (2026-12-07): escondidos en una cabaña detrás de la torre, sobre una mesa, con una lucecita tenue. Van en la mesa de la
    /// «Cabaña del norte» (la que no tiene libro en el atril), entre el tintero y la bandeja de papeles. Se pueden agarrar: Movable +
    /// Respawnable (MovablesSetup.MakeMovable), con collider de su caja. La lucecita es una linterna de Coco chiquita con el vidrio
    /// encendido por color (sin luz real, como las demás del Quest); también se agarra (modelos11), sin perfil de madera: no arde.
    /// Si falta un FBX, ese objeto no se arma.
    /// </summary>
    internal static class MapEasterEggs
    {
        /// <summary>Pluma de Coco (mismas medidas y pivote que la pluma de mojar: la punta en el pivote, el largo sobre X).</summary>
        public const string CocoPen = WhaProps.Writing + "SM_ToolPen_Coco";
        public const string InkWand = "WHA_InkWand";
        public const string SpellBook = "WHA_SpellBook";
        public const string PenName = "EasterEgg_CocoPen", WandName = "EasterEgg_InkWand", BookName = "EasterEgg_SpellBook", LampName = "EasterEgg_Lamp";

        /// <summary>Vidrio de la linterna: más tenue que <see cref="TowerBuilder.LanternGlow"/> (2,4; 1,6; 0,7).</summary>
        private static readonly Color DimGlow = new Color(1.3f, 0.95f, 0.5f);

        /// <summary>
        /// Arma los tres objetos y la linterna sobre la mesa de la cabaña <paramref name="cabin"/>. <paramref name="desk"/> es la altura
        /// local de la cubierta; las posiciones son locales de la cabaña (la mesa va en (−1,2; −1,35), 1,6 × 0,7, a lo largo de X).
        /// </summary>
        public static void Place(Transform cabin, Material material, float desk)
        {
            Egg(cabin, material, PenName, CocoPen, new Vector3(-1.6f, desk, -1.08f), 12f, 0.05f, "pluma de Coco");
            Egg(cabin, material, WandName, InkWand, new Vector3(-1.0f, desk, -1.12f), -6f, 0.2f, "varita de tinta");
            Egg(cabin, material, BookName, SpellBook, new Vector3(-1.3f, desk, -1.55f), 6f, 0.8f, "libro ilustrado");

            var old = GameObject.Find(LampName);
            if (old != null) Object.DestroyImmediate(old);
            var b = new LowPolyMesh();
            WhaProps.CocoLanternInto(b, Vector3.zero, 0.2f, DimGlow);
            var lamp = MapBuilder.Place(LampName, cabin, MapBuilder.SaveMesh(b.Build(LampName)), material,
                cabin.TransformPoint(new Vector3(-0.5f, desk, -1.58f)), cabin.rotation);
            lamp.AddComponent<BoxCollider>();
            // modelos11: se agarra como los otros tres (la PC1 la encontró sin Movable ni Respawnable). Latón y vidrio: sin perfil, no arde.
            MovablesSetup.MakeMovable(lamp, 0.3f, "linterna de Coco", null);
            Undo.RegisterCreatedObjectUndo(lamp, LampName);
        }

        /// <summary>
        /// Un objeto agarrable del FBX <paramref name="model"/>, apoyado sobre la mesa (se corre lo que el modelo tenga debajo del pivote) y
        /// acostado si el FBX viene parado (su lado más largo en Y).
        /// </summary>
        private static void Egg(Transform cabin, Material material, string name, string model, Vector3 local, float yaw, float mass, string label)
        {
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"{WhaProps.Folder}/{model}.fbx") == null)
            {
                Debug.LogWarning($"[Easter eggs] sin {model}.fbx: no se arma {name}");
                return;
            }
            var probe = new LowPolyMesh();
            WhaProps.BakePieces(probe, model, Matrix4x4.identity);
            var probeMesh = probe.Build(name + "_Probe");
            Bounds raw = probeMesh.bounds;
            Object.DestroyImmediate(probeMesh);
            Matrix4x4 lay = raw.size.y > Mathf.Max(raw.size.x, raw.size.z) ? Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 90f)) : Matrix4x4.identity;
            var b = new LowPolyMesh();
            WhaProps.BakePieces(b, model, lay);
            var mesh = b.Build(name);
            float lift = -mesh.bounds.min.y + 0.002f;
            mesh = MapBuilder.SaveMesh(mesh);
            var go = MapBuilder.Place(name, cabin, mesh, material, cabin.TransformPoint(local + Vector3.up * lift),
                cabin.rotation * Quaternion.Euler(0f, yaw, 0f));
            var col = go.AddComponent<BoxCollider>();
            col.center = mesh.bounds.center;
            col.size = Vector3.Max(mesh.bounds.size, new Vector3(0.02f, 0.02f, 0.02f));
            MovablesSetup.MakeMovable(go, mass, label, MovablesSetup.WoodProfile());
            Undo.RegisterCreatedObjectUndo(go, name);
        }
    }
}
