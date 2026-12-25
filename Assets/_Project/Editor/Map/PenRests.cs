using UnityEditor;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// plumas26 (Tamara: «hay tintero pero no plumas para dibujar; cada lienzo de tutorial debería tener una pluma cerca»): portaplumas
    /// estándar con una pluma REAL adentro (clon de la plantilla "Pen": mismo modelo y misma funcionalidad, con Respawnable, así NetWorld la
    /// registra como cuerpo de red y vuelve a su lugar al reiniciar). Es una bandejita de madera con bordes donde la pluma queda acostada sin
    /// rodar: sobre un poste al lado de cada atril de tutorial, o apoyada en la mesa al lado de cada tintero fijo. Idempotente por clave
    /// (borra la bandeja y la pluma del Build anterior por nombre).
    /// </summary>
    public static class PenRests
    {
        /// <summary>Prefijos de la bandeja y de su pluma (+ clave).</summary>
        public const string RestPrefix = "PenRest_", PenPrefix = "Pen_Rest_";
        /// <summary>Alto (m) del fondo de la bandeja sobre el piso cuando va en poste: a la mano, por debajo del lienzo.</summary>
        public const float PostHeight = 0.9f;
        /// <summary>Medidas de la bandeja (m): largo interior (la pluma mide 0,205), ancho interior, fondo, alto y grosor de los bordes.</summary>
        public const float InnerLength = 0.25f, InnerWidth = 0.07f, Floor = 0.015f, RimHeight = 0.025f, Rim = 0.015f;
        /// <summary>Distancia maxima (m) de un lienzo de tutorial a la pluma mas cercana (chequeo del smoke).</summary>
        public const float MaxCanvasDistance = 2f;

        private static readonly Color Wood = new Color(0.5f, 0.34f, 0.2f), DarkWood = new Color(0.33f, 0.22f, 0.13f);

        /// <summary>Largo y ancho exteriores de la bandeja (m).</summary>
        public static float OuterLength => InnerLength + Rim * 2f;
        public static float OuterWidth => InnerWidth + Rim * 2f;

        /// <summary>Portaplumas de pie en <paramref name="ground"/> (el pie); el largo de la bandeja va en el X local girado <paramref name="yaw"/>.</summary>
        public static GameObject OnPost(Transform parent, Material material, string key, Vector3 ground, float yaw) =>
            Build(parent, material, key, ground, yaw, PostHeight);

        /// <summary>Portaplumas apoyado en una mesa: <paramref name="deskTop"/> es el punto de la cubierta donde va su centro.</summary>
        public static GameObject OnDesk(Transform parent, Material material, string key, Vector3 deskTop, float yaw) =>
            Build(parent, material, key, deskTop, yaw, 0f);

        private static GameObject Build(Transform parent, Material material, string key, Vector3 at, float yaw, float post)
        {
            string restName = RestPrefix + key, penName = PenPrefix + key;
            foreach (string stale in new[] { restName, penName })
            {
                var old = GameObject.Find(stale);
                if (old != null) Object.DestroyImmediate(old);
            }
            var source = GameObject.Find("Pen");
            if (source == null) { Debug.LogWarning("[Plumas] sin la pluma de plantilla \"Pen\": no se arma " + restName); return null; }

            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            var rest = MapBuilder.Place(restName, parent, RestMesh(post), material, at, rot);
            rest.isStatic = true;
            // Colisiones: fondo y cuatro bordes en cajas (la pluma no se escurre), y el poste.
            float y0 = post;
            AddBox(rest, new Vector3(0f, y0 + Floor * 0.5f, 0f), new Vector3(OuterLength, Floor, OuterWidth));
            foreach (float s in new[] { -1f, 1f })
            {
                AddBox(rest, new Vector3(0f, y0 + Floor + RimHeight * 0.5f, s * (InnerWidth + Rim) * 0.5f), new Vector3(OuterLength, RimHeight, Rim));
                AddBox(rest, new Vector3(s * (InnerLength + Rim) * 0.5f, y0 + Floor + RimHeight * 0.5f, 0f), new Vector3(Rim, RimHeight, InnerWidth));
            }
            if (post > 0f) AddBox(rest, new Vector3(0f, post * 0.5f, 0f), new Vector3(0.07f, post, 0.07f));

            // La pluma, acostada a lo largo de la bandeja (como las de las mesas, TowerProps.Tools: su eje largo es Y, girado 90 en Z), un
            // poco por encima del fondo: cae y se asienta entre los bordes.
            var pen = Object.Instantiate(source);
            pen.name = penName;
            pen.transform.SetPositionAndRotation(rest.transform.TransformPoint(new Vector3(0f, y0 + Floor + 0.012f, 0f)), rot * Quaternion.Euler(0f, 0f, 90f));
            pen.transform.SetParent(parent, true);
            var respawn = pen.GetComponent<Respawnable>();
            if (respawn != null) Object.DestroyImmediate(respawn);
            pen.AddComponent<Respawnable>();
            Undo.RegisterCreatedObjectUndo(rest, restName);
            Undo.RegisterCreatedObjectUndo(pen, penName);
            return pen;
        }

        private static void AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>Malla de la bandeja (y del poste, con su base) compartida por todos los portaplumas de la misma altura.</summary>
        private static Mesh RestMesh(float post)
        {
            // modelos31: la bandeja y el pie del FBX, con el mismo hueco y bordes que los colliders; en las mesas, solo la bandeja.
            if (TowerBuilder.HasFurniture("SM_Portaplumas"))
            {
                var kit = new LowPolyMesh();
                WhaProps.BakePieces(kit, WhaProps.Furniture + "SM_Portaplumas", Matrix4x4.Translate(new Vector3(0f, post - PostHeight, 0f)), null,
                    part => post > 0f || part == "P_Bandeja");
                return MapBuilder.SaveMesh(kit.Build(post > 0f ? "PenRest_Post" : "PenRest_Desk"));
            }
            var b = new LowPolyMesh();
            float y0 = post;
            if (post > 0f)
            {
                b.Frustum(Matrix4x4.identity, 0.14f, 0.12f, 0f, 0.04f, 8, DarkWood, true);
                b.Frustum(Matrix4x4.identity, 0.032f, 0.026f, 0.04f, post, 6, Wood, false);
                b.Box(Matrix4x4.Translate(new Vector3(0f, post - 0.015f, 0f)), new Vector3(0.12f, 0.03f, 0.06f), DarkWood);   // soporte bajo la bandeja
            }
            b.Box(Matrix4x4.Translate(new Vector3(0f, y0 + Floor * 0.5f, 0f)), new Vector3(OuterLength, Floor, OuterWidth), DarkWood);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Box(Matrix4x4.Translate(new Vector3(0f, y0 + Floor + RimHeight * 0.5f, s * (InnerWidth + Rim) * 0.5f)), new Vector3(OuterLength, RimHeight, Rim), Wood);
                b.Box(Matrix4x4.Translate(new Vector3(s * (InnerLength + Rim) * 0.5f, y0 + Floor + RimHeight * 0.5f, 0f)), new Vector3(Rim, RimHeight, InnerWidth), Wood);
            }
            return MapBuilder.SaveMesh(b.Build(post > 0f ? "PenRest_Post" : "PenRest_Desk"));
        }
    }
}
