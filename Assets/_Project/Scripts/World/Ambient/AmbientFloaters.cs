using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Output;
using SpellSimulator.Rendering;
using SpellSimulator.World.Map;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Objetos que flotan de ambiente (pedido de Tamara 2026-12-07): hojas de papel que giran despacio entre los puestos del
    /// bazar (el viento del hechizo las corre, ambiente 6), y libros que orbitan la torre a media altura. Sin Rigidbody ni collider (son
    /// decorado: no se agarran ni estorban); llevan el efecto de «dejado flotando» de <see cref="FloatVisual"/> para verse
    /// igual que lo que deja flotando el jugador, y el mismo vaiven que <see cref="PinnedBody"/>. Se ocultan lejos del jugador.
    /// Sin allocations por frame.
    /// </summary>
    public class AmbientFloaters : MonoBehaviour
    {
        /// <summary>Vaiven de PinnedBody (3 cm, 1.3 rad/s, balanceo 1.2°, deriva 1.5 cm), igual que lo dejado flotando.</summary>
        private const float BobHeight = 0.03f, BobSpeed = 1.3f, SwayDegrees = 1.2f, DriftMeters = 0.015f;
        public const float PaperRange = 40f, BookRange = 70f;
        public const float BookOrbitRadius = 8.8f;

        // Los tres papeles del Archivo ya no son decorado (ambiente 6): son objetos reales que flotan, se agarran y se los lleva el
        // viento del hechizo (ArchivePaper_*, los arma Editor/Map/MapArchivePapers en el Build). Aca quedan los del bazar.
        /// <summary>Papeles del bazar (x, z respecto del centro del Archivo; alto sobre el piso).</summary>
        private static readonly Vector3[] BazaarPapers = { new Vector3(-2.5f, 2.6f, -16.5f), new Vector3(2.8f, 2.3f, -18f) };
        /// <summary>Libros de la torre: alto sobre la base, angulo inicial (grados), velocidad angular (grados/s).</summary>
        private static readonly Vector3[] TowerBooks = { new Vector3(6f, 20f, 6f), new Vector3(8.5f, 140f, 5f), new Vector3(10.5f, 260f, 7f) };
        private static readonly Color[] BookCovers =
        {
            new Color(0.62f, 0.2f, 0.18f), new Color(0.22f, 0.32f, 0.6f), new Color(0.24f, 0.45f, 0.3f)
        };

        private struct Floater
        {
            public Transform transform;
            public Vector3 home;
            public float phase, spin, orbitAngle, orbitSpeed;
            /// <summary>Papeles: corrimiento suavizado por el viento del hechizo, angulo de giro acumulado y exposicion reciente.</summary>
            public Vector3 offset;
            public float spinAngle, exposure;
            public bool orbits;
        }

        private Floater[] floaters;
        private Mesh sheetMesh;
        private Mesh[] bookMeshes;
        private Material material;
        private Vector3 archiveCenter, towerBase;
        private bool papersOn = true, booksOn = true;

        /// <summary>La instancia viva; null si la escena no tiene ambiente.</summary>
        public static AmbientFloaters Current { get; private set; }
        /// <summary>Cantidad de papeles y de libros armados (para el smoke).</summary>
        public int Papers { get; private set; }
        public int Books { get; private set; }
        /// <summary>Mayor corrimiento (m) que el viento del hechizo le hace hoy a un papel (smoke y capturas).</summary>
        public float LargestOffset { get; private set; }
        /// <summary>Muestra todo aunque el jugador este lejos (capturas del harness).</summary>
        public bool ForceVisible { get; set; }

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        private void Start()
        {
            material = FindStylizedMaterial();
            archiveCenter = Ground(ValleyShape.ArchiveCenter);
            towerBase = Ground(ValleyShape.TowerCenter);
            sheetMesh = AmbientMeshes.Sheet(0.24f, 0.32f, 0.025f, 4);
            bookMeshes = new Mesh[BookCovers.Length];
            for (int i = 0; i < BookCovers.Length; i++) bookMeshes[i] = AmbientMeshes.Book(new Vector3(0.34f, 0.08f, 0.46f), BookCovers[i]);

            floaters = new Floater[BazaarPapers.Length + TowerBooks.Length];
            int n = 0;
            foreach (var p in BazaarPapers) floaters[n++] = MakePaper(p);
            Papers = n;
            for (int i = 0; i < TowerBooks.Length; i++) floaters[n++] = MakeBook(i);
            Books = TowerBooks.Length;
        }

        private void OnDestroy()
        {
            if (sheetMesh != null) Destroy(sheetMesh);
            if (bookMeshes != null) foreach (var m in bookMeshes) if (m != null) Destroy(m);
        }

        private static Vector3 Ground(Vector2 xz) => new Vector3(xz.x, ValleyShape.Height(xz.x, xz.y), xz.y);

        private Floater MakePaper(Vector3 local)
        {
            Vector3 home = new Vector3(archiveCenter.x + local.x, 0f, archiveCenter.z + local.z);
            home.y = ValleyShape.Height(home.x, home.z) + local.y;
            var go = MakeObject("AmbientPaper", sheetMesh, home);
            return new Floater
            {
                transform = go.transform, home = home, phase = Random.Range(0f, 10f),
                spin = Random.Range(10f, 18f) * (Random.value < 0.5f ? -1f : 1f)
            };
        }

        private Floater MakeBook(int i)
        {
            Vector3 b = TowerBooks[i];
            var go = MakeObject("AmbientBook", bookMeshes[i % bookMeshes.Length], towerBase + Vector3.up * b.x);
            return new Floater
            {
                transform = go.transform, home = towerBase + Vector3.up * b.x, phase = Random.Range(0f, 10f),
                orbits = true, orbitAngle = b.y, orbitSpeed = b.z
            };
        }

        private GameObject MakeObject(string name, Mesh mesh, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            FloatVisual.Attach(go);
            return go;
        }

        private void Update()
        {
            if (floaters == null) return;
            Transform viewer = AmbientWind.Viewer();
            if (viewer == null) return;
            Vector3 eye = viewer.position;
            var wind = AmbientWind.Current;
            float gust = wind != null ? wind.Gust : 0f;
            Vector3 windDir = wind != null ? wind.Direction : Vector3.right;

            bool papers = ForceVisible || FlatDistance(eye, archiveCenter) < PaperRange;
            bool books = ForceVisible || FlatDistance(eye, towerBase) < BookRange;
            if (papers != papersOn || books != booksOn)
            {
                papersOn = papers;
                booksOn = books;
                for (int i = 0; i < floaters.Length; i++)
                {
                    bool on = floaters[i].orbits ? books : papers;
                    GameObject go = floaters[i].transform.gameObject;
                    // El anillo y las motas de FloatVisual viven en un objeto aparte: se apagan antes de ocultar el papel/libro.
                    if (!on) FloatVisual.Detach(go);
                    go.SetActive(on);
                    if (on) FloatVisual.Attach(go);
                }
            }

            float t = Time.time, dt = Time.deltaTime;
            var fields = MagicField.Active;
            float largest = 0f;
            for (int i = 0; i < floaters.Length; i++)
            {
                ref Floater f = ref floaters[i];
                if (f.orbits ? !books : !papers) continue;
                float ph = t * BobSpeed + f.phase;
                Vector3 bob = new Vector3(Mathf.Sin(ph * 0.7f) * DriftMeters, Mathf.Sin(ph) * BobHeight, Mathf.Cos(ph * 0.6f) * DriftMeters);
                if (f.orbits)
                {
                    f.orbitAngle += f.orbitSpeed * Time.deltaTime;
                    float a = f.orbitAngle * Mathf.Deg2Rad;
                    Vector3 radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 pos = f.home + radial * BookOrbitRadius + bob * 4f;
                    Vector3 tangent = new Vector3(-radial.z, 0f, radial.x);
                    // El libro va de canto en la direccion de la orbita, apenas inclinado y cabeceando despacio.
                    Quaternion rot = Quaternion.LookRotation(tangent, Vector3.up) *
                                     Quaternion.Euler(Mathf.Sin(ph * 0.5f) * 8f, 0f, 12f + Mathf.Sin(ph * 0.35f) * 6f);
                    f.transform.SetPositionAndRotation(pos, rot);
                }
                else
                {
                    // Papel: gira despacio sobre si mismo, cabecea un poco y la rafaga lo corre unos centimetros. Un hechizo de
                    // viento lo corre hasta 2,5 m (suavizado, sin fisica: AmbientFloatMath), lo hace girar y vuelve solo en ~5 s.
                    Vector3 at = f.home + f.offset;
                    float e = 0f;
                    Vector3 target = Vector3.zero;
                    for (int k = 0; k < fields.Count; k++)
                    {
                        var field = fields[k];
                        if (field == null || field.Element != ElementType.Wind) continue;
                        float x = field.ExposureAt(at);
                        if (x <= e) continue;
                        e = x;
                        target = AmbientFloatMath.Target(x, AmbientFloatMath.PushDirection(at, field.Frame.Origin, field.MainDirection));
                    }
                    f.offset = AmbientFloatMath.Step(f.offset, target, dt);
                    f.exposure = Mathf.Max(e, f.exposure - dt * 0.4f);
                    f.spinAngle += (f.spin + Mathf.Sign(f.spin) * AmbientFloatMath.SpinBoost * f.exposure) * dt;
                    largest = Mathf.Max(largest, f.offset.magnitude);
                    Vector3 pos = f.home + f.offset + bob + windDir * (gust * AmbientFloatMath.BreezeMeters);
                    float yaw = f.spinAngle + f.phase * 40f;
                    float flap = 8f * gust + 30f * f.exposure;
                    Quaternion rot = Quaternion.Euler(Mathf.Sin(ph * 0.8f) * (SwayDegrees + 7f + flap), yaw,
                                                      Mathf.Cos(ph * 0.65f) * (SwayDegrees + 5f + flap * 0.75f));
                    f.transform.SetPositionAndRotation(pos, rot);
                }
            }
            LargestOffset = largest;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>El material estilizado del mapa (tronco de un arbol); si no hay, el URP/Lit de runtime.</summary>
        private static Material FindStylizedMaterial()
        {
            var trees = GameObject.Find("Trees");
            if (trees != null)
            {
                var r = trees.GetComponentInChildren<MeshRenderer>();
                if (r != null && r.sharedMaterials.Length > 0 && r.sharedMaterials[0] != null) return r.sharedMaterials[0];
            }
            return RuntimeMaterials.SharedLit;
        }
    }
}
