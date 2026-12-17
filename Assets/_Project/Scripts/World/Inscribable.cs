using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;

namespace SpellSimulator.World
{
    /// <summary>
    /// Superficie del entorno donde se puede dibujar un sello (el piso, las paredes de la torre, cajas, pesas...).
    /// Al empezar un trazo sobre ella, la herramienta recibe una "calcomania" de tinta (un lienzo transparente pegado
    /// a la superficie, del tamaño de decalSize); si ya hay una bajo el rayo se reutiliza. El hechizo sale por la cara
    /// que mira hacia afuera de la superficie. Ver <see cref="InscribedDecal"/>.
    /// </summary>
    public class Inscribable : MonoBehaviour
    {
        /// <summary>
        /// Tope blando: pasado esto solo se descartan calcomanias viejas (EvictAgeSeconds) y lejanas (EvictDistance) del jugador, para que un sello grande
        /// hecho de muchos trazos no pierda los primeros mientras se termina. HardMaxDecals es el tope duro (se descarta la mas vieja).
        /// </summary>
        public const int MaxDecals = 16, HardMaxDecals = 40;
        public const float EvictAgeSeconds = 45f, EvictDistance = 25f;

        [SerializeField, Tooltip("Lado (m) de la calcomania que se crea al dibujar.")]
        private float decalSize = 1.2f;
        [SerializeField, Tooltip("Resolucion por metro de la calcomania (textura del lienzo).")]
        private int pixelsPerMeter = 300;
        [SerializeField] private Material decalMaterial;
        [SerializeField] private Material brushMaterial;
        [SerializeField] private SpellCaster caster;

        private static readonly List<InscribedDecal> decals = new List<InscribedDecal>();

        /// <summary>
        /// multiplayer22: se creó una calcomanía en esta máquina (la sincroniza <c>Net.NetCanvasSync</c>: los demás arman la suya en el mismo
        /// lugar y los trazos viajan como los de cualquier lienzo). No se avisa mientras <see cref="SuppressDecalEvents"/> (la que vino de la red).
        /// </summary>
        public static event System.Action<InscribedDecal> DecalCreated;
        /// <summary>multiplayer22: una calcomanía se destruyó (descarte, reinicio, superficie rota).</summary>
        public static event System.Action<InscribedDecal> DecalRemoved;
        /// <summary>multiplayer22: true mientras la red arma una calcomanía que pidió otra máquina (no se vuelve a anunciar).</summary>
        public static bool SuppressDecalEvents;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDecalEvents() { DecalCreated = null; DecalRemoved = null; SuppressDecalEvents = false; }

        public static int DecalCount => decals.Count;

        /// <summary>
        /// Superficie "de reserva": el piso. Cualquier collider solido y estatico del mapa (mesas, rocas, arboles, paredes de las
        /// estructuras, el espejo) que no tenga su propio <see cref="Inscribable"/> se dibuja con la configuracion de esta. Antes solo
        /// se podia dibujar en lo marcado a mano (piso, torre, plataforma y movibles) y en el resto no pasaba nada (KI-251).
        /// </summary>
        public static Inscribable Fallback { get; private set; }

        /// <summary>Capas donde no se dibuja (jugador, avatar local, brazos, escombros); -1 si la capa no existe, que no coincide con ninguna.</summary>
        private static int[] playerLayers;

        private void Awake()
        {
            if (Fallback == null || gameObject.name == "Terrain") Fallback = this;
        }

        private void OnDestroy()
        {
            if (Fallback == this) Fallback = null;
        }

        /// <summary>La superficie que dibuja sobre este collider: la suya (en los padres) o, si es un solido estatico, la de reserva.</summary>
        public static Inscribable FindFor(Collider collider)
        {
            if (collider == null) return null;
            Inscribable own = collider.GetComponentInParent<Inscribable>();
            if (own != null) return own;
            if (collider.isTrigger) return null;
            // Lo que se mueve o se agarra decide su dueno; un cuerpo cinematico fijo (un banco del laboratorio) cuenta como estatico.
            Rigidbody body = collider.attachedRigidbody;
            if (body != null && !body.isKinematic) return null;
            if (collider.GetComponentInParent<DrawingCanvas>() != null) return null;
            if (collider.GetComponentInParent<PhysicalTool>() != null || collider.GetComponentInParent<Stamp>() != null ||
                collider.GetComponentInParent<Inkwell>() != null || collider.GetComponentInParent<Player.PlayerMovement>() != null) return null;
            // LayerToName crea un string por llamada (y FindFor corre cada cuadro al dibujar en una calcomanía): se comparan números.
            if (playerLayers == null)
                playerLayers = new[] { LayerMask.NameToLayer("Player"), LayerMask.NameToLayer("LocalAvatar"), LayerMask.NameToLayer("FirstPersonArms"), LayerMask.NameToLayer("Debris") };
            int l = collider.gameObject.layer;
            for (int i = 0; i < playerLayers.Length; i++) if (playerLayers[i] == l) return null;
            return Fallback;
        }

        /// <summary>Lado de la calcomania para una superficie adoptada: lo que cabe en su cara (0,9 de las dos medidas mayores del collider).</summary>
        public static float FitSize(Bounds bounds, float maxSize)
        {
            Vector3 s = bounds.size;
            float a = Mathf.Max(s.x, Mathf.Max(s.y, s.z));
            float c = Mathf.Min(s.x, Mathf.Min(s.y, s.z));
            float b = s.x + s.y + s.z - a - c; // la del medio
            return Mathf.Clamp(Mathf.Min(a, b) * 0.9f, 0.3f, maxSize);
        }

        public void Configure(float size, Material decal, Material brush, SpellCaster spellCaster)
        {
            decalSize = size;
            pixelsPerMeter = 300;
            decalMaterial = decal;
            brushMaterial = brush;
            caster = spellCaster;
        }

        /// <summary>Crea la calcomania en el punto golpeado. viewDirection = hacia donde mira quien dibuja.</summary>
        public DrawingCanvas CreateDecal(RaycastHit hit, Vector3 viewDirection, float sizeOverride = 0f)
        {
            // Un sello chico en una calcomania enorme no se lee (el anillo tiene un radio minimo relativo al lienzo):
            // las estampas piden una calcomania a su medida.
            float size = sizeOverride > 0f ? sizeOverride : decalSize;
            if (decalMaterial == null || brushMaterial == null) return null;

            // Superficie adoptada (sin Inscribable propio): la calcomania cabe en su cara.
            if (sizeOverride <= 0f && hit.collider != null && hit.collider.GetComponentInParent<Inscribable>() != this)
                size = FitSize(hit.collider.bounds, size);

            // Espejo: la tinta va sobre el vidrio (no sobre la caja de colision, que queda detras de la luna).
            if (TryMirrorDecal(hit, size, out Vector3 mirrorPos, out Quaternion mirrorRot, out float mirrorSize))
                return CreateDecalAt(mirrorPos, mirrorRot, mirrorSize, hit.collider);

            Vector3 normal = hit.normal;
            Vector3 top = Vector3.ProjectOnPlane(viewDirection, normal);
            // Piso: el borde de arriba se aleja de quien mira. Pared: el borde de arriba es arriba.
            if (Mathf.Abs(normal.y) < 0.6f || top.sqrMagnitude < 1e-4f) top = Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(-normal, top);
            return CreateDecalAt(hit.point + normal * 0.006f, rotation, size, hit.collider);
        }

        /// <summary>
        /// espejo30: si el collider golpeado es el de un espejo (<see cref="PlanarMirror"/> en sus hijos), calcula la calcomania sobre
        /// la luna: en su plano, de cara a quien mira, del tamaño que cabe en el vidrio y adentro de sus bordes.
        /// </summary>
        public static bool TryMirrorDecal(RaycastHit hit, float requestedSize, out Vector3 position, out Quaternion rotation, out float size)
        {
            position = default; rotation = default; size = 0f;
            Collider col = hit.collider;
            if (col == null) return false;
            PlanarMirror mirror = col.GetComponentInChildren<PlanarMirror>();
            if (mirror == null) return false;
            var filter = mirror.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) return false;

            Transform pane = mirror.transform;
            Bounds b = filter.sharedMesh.bounds;
            Vector3 paneCenter = pane.TransformPoint(new Vector3(b.center.x, b.center.y, 0f));
            Vector3 normal = pane.forward;
            Vector3 right = pane.right, up = pane.up;
            float halfW = b.extents.x * Mathf.Abs(pane.lossyScale.x), halfH = b.extents.y * Mathf.Abs(pane.lossyScale.y);
            size = MirrorInkMath.DecalSize(requestedSize, halfW, halfH);
            Vector3 center = MirrorInkMath.DecalCenter(hit.point, paneCenter, normal);
            position = MirrorInkMath.KeepInside(center, paneCenter + normal * MirrorInkMath.Lift, right, up, halfW, halfH, size);
            rotation = Quaternion.LookRotation(-normal, up);
            return true;
        }

        /// <summary>
        /// multiplayer22: arma una calcomanía con posición y giro ya calculados (su frente apunta a la superficie). La usa
        /// <see cref="CreateDecal"/> y la red, para copiar la de otro jugador. <paramref name="surface"/>: el collider al que se pega (puede ser null).
        /// </summary>
        public DrawingCanvas CreateDecalAt(Vector3 position, Quaternion rotation, float size, Collider surface)
        {
            if (decalMaterial == null || brushMaterial == null || size <= 0f) return null;
            var go = new GameObject("InkDecal") { layer = LayerMask.NameToLayer("Canvas") };
            go.SetActive(false); // los componentes se despiertan al activarlo, con todo ya configurado
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = new Vector3(size, size, 0.02f);

            go.AddComponent<MeshFilter>().sharedMesh = Quad();
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = decalMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            // Trigger: el rayo de dibujo lo ve (pide triggers) pero el cuerpo y la fisica lo atraviesan; una calcomania
            // vacia es invisible y no debe sentirse como una pared o una mesa en el aire (KI-235).
            var box = go.AddComponent<BoxCollider>();
            box.size = Vector3.one;
            box.isTrigger = true;

            var canvas = go.AddComponent<DrawingCanvas>();
            canvas.Prepare(Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(pixelsPerMeter * size, 384f)), 128, 1024), brushMaterial, new Color(0f, 0f, 0f, 0f), 0.02f, EmissionSide.InkSide);
            var decal = go.AddComponent<InscribedDecal>();
            decal.Init(canvas, caster, surface, size);
            decal.SetOwner(this);
            go.SetActive(true);

            Register(decal);
            if (!SuppressDecalEvents) DecalCreated?.Invoke(decal);
            return canvas;
        }

        private static void Register(InscribedDecal decal)
        {
            decals.Add(decal);
            Transform viewer = Camera.main != null ? Camera.main.transform : null;
            while (decals.Count > MaxDecals)
            {
                int victim = decals.Count > HardMaxDecals ? 0 : -1;
                for (int i = 0; victim < 0 && i < decals.Count - 1; i++) // la recien creada (ultima) nunca se descarta
                {
                    InscribedDecal d = decals[i];
                    if (d == null) { victim = i; break; }
                    bool old = Time.time - d.CreatedAt > EvictAgeSeconds;
                    bool far = viewer == null || (d.transform.position - viewer.position).sqrMagnitude > EvictDistance * EvictDistance;
                    if (old && far) victim = i;
                }
                if (victim < 0) break;
                if (decals[victim] != null) Destroy(decals[victim].gameObject);
                decals.RemoveAt(victim);
            }
        }

        internal static void Unregister(InscribedDecal decal)
        {
            decals.Remove(decal);
            DecalRemoved?.Invoke(decal);
        }

        /// <summary>Borra todas las calcomanias (reinicio del mundo).</summary>
        public static void ClearAll()
        {
            for (int i = decals.Count - 1; i >= 0; i--)
                if (decals[i] != null) Destroy(decals[i].gameObject);
            decals.Clear();
        }

        private static Mesh quad;

        private static Mesh Quad()
        {
            if (quad != null) return quad;
            // Misma orientacion que el lienzo de papel: cara visible hacia -Z, bounds de -0.5 a 0.5.
            quad = new Mesh { name = "InkDecalQuad" };
            quad.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            quad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            quad.RecalculateBounds();
            return quad;
        }
    }
}
