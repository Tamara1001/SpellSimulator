using UnityEditor;
using UnityEngine;
using SpellSimulator.Reactions;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Papeles que flotan en el Archivo y se pueden agarrar (ambiente 6, Tamara 2026-12-07). Antes eran decorado de
    /// AmbientFloaters; ahora son objetos reales: Movable liviano (hoja de papel, con revoloteo <see cref="Flutter"/>), que arranca
    /// flotando (<see cref="StartsFloating"/>; desde flotar-fisico con fisica: el viento del hechizo lo empuja y sigue flotando; <see cref="WindUnpins"/> quedo como marca) (antes: deja de flotar y lo
    /// mueve la fisica) y vuelve a flotar en su lugar con el reinicio del mundo (<see cref="Respawnable"/>). Los arma
    /// <see cref="MapBuilder.Build"/> despues de las estructuras; la tanda los crea en la escena actual con un script.
    /// </summary>
    public static class MapArchivePapers
    {
        private const string PaperProfilePath = "Assets/_Project/Data/Materials/Papel.asset";
        /// <summary>Masa (kg) de una hoja (como las del campo de viento) y arrastre del aire: planea y revolotea.</summary>
        private const float Mass = 0.02f, AirDrag = 1.2f;
        private static readonly Vector3 Size = new Vector3(0.24f, 0.004f, 0.32f);

        /// <summary>
        /// Donde flotan: (x, z) respecto del centro del Archivo, alto (m) sobre el piso y giro. Los mismos lugares que los papeles
        /// de decorado de antes, pero mas bajos (1,45-1,7 m en vez de 1,9-2,4) para que se alcancen con la mano.
        /// </summary>
        private static readonly Vector4[] Spots =
        {
            new Vector4(3.4f, 1.55f, 2.9f, 25f), new Vector4(-3.4f, 1.7f, 2.9f, -40f), new Vector4(-2.9f, 1.45f, -3.4f, 70f),
        };

        public const string NamePrefix = "ArchivePaper_";
        public static int Count => Spots.Length;

        /// <summary>Crea (o rehace) los papeles. Devuelve cuantos creo.</summary>
        public static int Build(Transform map, Material material)
        {
            var parentGo = GameObject.Find("Struct_Archive");
            Transform parent = parentGo != null ? parentGo.transform : map;
            var mesh = MapBuilder.SaveMesh(SheetMesh().Build("Prop_ArchivePaper"));
            var profile = AssetDatabase.LoadAssetAtPath<MaterialProfile>(PaperProfilePath);
            Vector2 c = ValleyShape.ArchiveCenter;
            int n = 0;
            for (int i = 0; i < Spots.Length; i++)
            {
                string name = NamePrefix + i;
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
                Vector4 s = Spots[i];
                float x = c.x + s.x, z = c.y + s.z;
                Vector3 at = new Vector3(x, FloorY(x, z) + s.y, z);
                var go = MapBuilder.Place(name, parent, mesh, material, at, Quaternion.Euler(12f, s.w, -6f));
                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(Size.x, 0.02f, Size.z);
                col.center = new Vector3(0f, 0.002f, 0f);
                MovablesSetup.MakeMovable(go, Mass, "hoja", profile);
                var rb = go.GetComponent<Rigidbody>();
                rb.linearDamping = AirDrag;
                rb.angularDamping = Mathf.Min(1f, AirDrag * 0.4f);
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                go.AddComponent<Flutter>();
                go.AddComponent<StartsFloating>();
                go.AddComponent<WindUnpins>();
                Undo.RegisterCreatedObjectUndo(go, name);
                n++;
            }
            return n;
        }

        /// <summary>Alto del piso en (x, z): lo mas alto entre el terreno y lo que haya construido debajo (el piso del Archivo).</summary>
        private static float FloorY(float x, float z)
        {
            float ground = MapBuilder.Ground(x, z).y;
            var from = new Vector3(x, ground + 4f, z);
            foreach (var hit in Physics.RaycastAll(from, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.point.y > ground && hit.point.y < ground + 1.2f && hit.collider.attachedRigidbody == null) ground = hit.point.y;
            return ground;
        }

        /// <summary>Hoja (24 × 32 cm) con cuatro renglones de tinta, apoyada sobre su cara de abajo (pivote en el centro).</summary>
        private static LowPolyMesh SheetMesh()
        {
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.identity, Size, new Color(0.96f, 0.93f, 0.84f));
            Color ink = new Color(0.25f, 0.27f, 0.36f);
            for (int i = 0; i < 4; i++)
                b.Box(Matrix4x4.Translate(new Vector3(-0.02f + (i == 3 ? -0.03f : 0f), Size.y * 0.5f + 0.0006f, 0.1f - i * 0.055f)),
                      new Vector3(i == 3 ? 0.1f : 0.16f, 0.001f, 0.006f), ink);
            return b;
        }
    }
}
