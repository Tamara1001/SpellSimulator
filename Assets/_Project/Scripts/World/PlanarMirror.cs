using System.Collections.Generic;
using SpellSimulator.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Espejo de pie WHA (W4), espejo FALSO (espejo18, 2026-12-08; antes: una camara en el ojo reflejado que dibujaba en una
    /// RenderTexture). Va en la malla de la luna (ovalo con uv 0–1 en su caja, mirando a +Z local); el plano es el de este
    /// transform y su normal, <c>transform.forward</c>.
    /// <para>Como se ve: detras del vidrio hay una copia reflejada del cuarto cercano (una sola malla horneada en el Build por
    /// <c>WhaMirror.BakeReflection</c>: el hijo <see cref="RoomName"/> de la raiz del espejo, con copias <c>*_Reflejo</c> de los
    /// materiales StylizedLit) y de los cuerpos cercanos (<see cref="MirrorSubjects"/>: el propio y los remotos, con
    /// <see cref="MirrorAvatarCopy"/>). La luna abre el hueco con el stencil (marca, borrado a la niebla del espejo y sello, ver
    /// MirrorPane.shader) y las copias solo se dibujan ahi. Las copias se iluminan en el punto original y se funden a la niebla
    /// entre <see cref="FakeMirrorMath.FadeStart"/> y <see cref="FakeMirrorMath.FadeEnd"/> m: lo de lejos no se copia.</para>
    /// <para>Costo: nada de camaras ni texturas. Solo se prende con el jugador adelante, cerca (5 m; 4,5 en VR, espejo21) y la luna en
    /// vista; ahi se dibujan el cuarto (una malla, un submesh por material) y los cuerpos a menos de 4,5 m del vidrio (pieles que
    /// comparten huesos: no se copia la pose). Lejos, de espaldas o fuera de vista, la luna queda pintada y todo apagado.</para>
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    [DefaultExecutionOrder(1000)]   // despues de las poses del cuadro (PlayerAvatar, NetPlayer): el pelo se dibuja donde quedo
    public class PlanarMirror : MonoBehaviour
    {
        /// <summary>Nombre del cuarto reflejado horneado (hijo de la raiz del espejo).</summary>
        public const string RoomName = "Reflejo";

        [SerializeField, Tooltip("Más lejos que esto (m) el reflejo se apaga y queda el color pintado (PC).")]
        private float maxDistance = FakeMirrorMath.ShowDistance;
        [SerializeField, Tooltip("Lo mismo en VR (m).")]
        private float maxDistanceVr = FakeMirrorMath.ShowDistanceVr;
        [SerializeField, Tooltip("Se reflejan los cuerpos a menos de esto (m) delante del vidrio.")]
        private float reflectRange = FakeMirrorMath.ReflectRange;
        [SerializeField, Tooltip("Niebla del fondo del reflejo: el color del ambiente (ecuador) por este factor.")]
        private float fogDarken = 0.85f;

        private static readonly int MirrorOn = Shader.PropertyToID("_MirrorOn");
        private static readonly int MirrorPlane = Shader.PropertyToID("_MirrorPlane");
        private static readonly int MirrorFogColor = Shader.PropertyToID("_MirrorFogColor");
        private static readonly int MirrorFade = Shader.PropertyToID("_MirrorFade");

        private readonly Plane[] frustum = new Plane[6];
        private readonly Dictionary<Transform, MirrorAvatarCopy> copies = new Dictionary<Transform, MirrorAvatarCopy>();
        private readonly List<Transform> gone = new List<Transform>();
        private Renderer pane;
        private Renderer room;
        private Material[] painted;
        private MaterialPropertyBlock block;
        private Vector3 localCenter;
        private Vector2 localHalf = new Vector2(0.3f, 0.4f);
        private float fade;
        private bool active;

        /// <summary>¿Se ve el reflejo (en el último cuadro preparado)?</summary>
        public bool IsRendering => active;

        /// <summary>¿Tiene el cuarto reflejado horneado? (sin él solo se reflejan los cuerpos, sobre la niebla).</summary>
        public bool HasRoom => room != null;

        /// <summary>Cuerpos reflejados en el último cuadro preparado.</summary>
        public int ReflectedBodies { get; private set; }

        private void Awake()
        {
            pane = GetComponent<Renderer>();
            pane.shadowCastingMode = ShadowCastingMode.Off;
            painted = pane.sharedMaterials;
            block = new MaterialPropertyBlock();
            var filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                Bounds b = filter.sharedMesh.bounds;
                localCenter = new Vector3(b.center.x, b.center.y, 0f);
                localHalf = new Vector2(Mathf.Max(0.01f, b.extents.x), Mathf.Max(0.01f, b.extents.y));
            }
            room = FindRoom();
            if (room != null) room.enabled = false;
        }

        private Renderer FindRoom()
        {
            for (Transform t = transform.parent; t != null; t = t.parent)
            {
                Transform r = t.Find(RoomName);
                if (r != null) return r.GetComponent<Renderer>();
            }
            return null;
        }

        private void OnDisable()
        {
            SetActive(false);
            fade = 0f;
        }

        private void OnDestroy()
        {
            foreach (var pair in copies) pair.Value.Dispose();
            copies.Clear();
        }

        private void LateUpdate() => Prepare();

        /// <summary>Decide y prepara el reflejo de este cuadro (lo llama LateUpdate; el harness también, a mano).</summary>
        public void Prepare()
        {
            if (!Application.isPlaying || pane == null) return;
            Camera main = Camera.main;
            if (main == null) { SetActive(false); return; }

            bool vr = PlatformDetector.IsVR;
            Vector3 normal = transform.forward;
            Vector3 center = transform.TransformPoint(localCenter);
            GeometryUtility.CalculateFrustumPlanes(main, frustum);
            bool inView = GeometryUtility.TestPlanesAABB(frustum, pane.bounds);
            Vector3 viewer = main.transform.position;
            // Ejes y semiejes de la luna en el mundo (con la escala y la inclinación del marco).
            Vector3 rightW = transform.TransformVector(new Vector3(localHalf.x, 0f, 0f));
            Vector3 upW = transform.TransformVector(new Vector3(0f, localHalf.y, 0f));
            Vector2 half = new Vector2(rightW.magnitude, upW.magnitude);
            Vector3 right = rightW / half.x, up = upW / half.y;
            // Distancia al punto de la luna más cercano, no al centro (espejo11: la luna de cuerpo entero es alta).
            Vector3 nearest = MirrorPortalMath.NearestPointOnPane(viewer, center, right, up, half);
            // rendimiento26 (W10 / V11): «Espejo» en Ajustes → Rendimiento acorta el alcance (Cerca) o lo deja siempre pintado (Apagado).
            float range = Rendering.GraphicsQuality.Profile.MirrorRange;
            bool on = range > 0f && MirrorMath.ShouldRender(viewer, nearest, normal, (vr ? maxDistanceVr : maxDistance) * range, inView);
            fade = MirrorMath.Fade(fade, on, Time.unscaledDeltaTime);
            bool draw = fade > 0f && inView && Vector3.Dot(viewer - center, normal) > MirrorMath.MinFrontDistance;
            if (!SetActive(draw)) return;

            Vector4 plane = FakeMirrorMath.Plane(center, normal);
            Shader.SetGlobalVector(MirrorPlane, plane);
            Shader.SetGlobalVector(MirrorFade, new Vector4(FakeMirrorMath.FadeStart, FakeMirrorMath.FadeEnd, 0f, 0f));
            Shader.SetGlobalColor(MirrorFogColor, FogColor());
            pane.GetPropertyBlock(block);
            block.SetFloat(MirrorOn, fade);
            pane.SetPropertyBlock(block);
            ReflectBodies(plane, center, normal, right);
        }

        /// <summary>Niebla del fondo: el ambiente del ecuador (trilight) o el plano, un poco más oscuro, sin alfa.</summary>
        private Color FogColor()
        {
            Color c = RenderSettings.ambientMode == AmbientMode.Trilight ? RenderSettings.ambientEquatorColor : RenderSettings.ambientLight;
            c *= fogDarken;
            c.a = 1f;
            return c;
        }

        /// <summary>Prende o apaga el reflejo (materiales de la luna, cuarto y cuerpos). Devuelve si quedó prendido.</summary>
        private bool SetActive(bool on)
        {
            Material[] pass = on ? MirrorMaterials.Pane(painted != null && painted.Length > 0 ? painted[0] : null) : null;
            if (on && pass == null) on = false;   // faltan los shaders: queda pintada
            if (on == active) return active;
            active = on;
            if (pane != null)
            {
                pane.sharedMaterials = on ? pass : painted;
                if (!on)
                {
                    pane.GetPropertyBlock(block);
                    block.SetFloat(MirrorOn, 0f);
                    pane.SetPropertyBlock(block);
                }
            }
            if (room != null) room.enabled = on;
            if (!on)
            {
                foreach (var pair in copies) pair.Value.SetVisible(false);
                ReflectedBodies = 0;
            }
            return active;
        }

        private void ReflectBodies(Vector4 plane, Vector3 center, Vector3 normal, Vector3 right)
        {
            int shown = 0;
            int frame = Time.frameCount;
            IReadOnlyList<Transform> bodies = MirrorSubjects.All;
            for (int i = 0; i < bodies.Count; i++)
            {
                Transform body = bodies[i];
                if (body == null) continue;
                copies.TryGetValue(body, out MirrorAvatarCopy copy);
                bool near = body.gameObject.activeInHierarchy
                            && FakeMirrorMath.InReflectRange(body.position, center, normal, right, reflectRange, FakeMirrorMath.ReflectHalfWidth);
                if (!near) { copy?.SetVisible(false); continue; }
                if (copy == null)
                {
                    copy = new MirrorAvatarCopy(body, transform, gameObject.layer);
                    copies[body] = copy;
                }
                copy.Sync(plane, frame);
                shown++;
            }
            ReflectedBodies = shown;

            // Cuerpos destruidos (jugador que se fue): se borran sus clones.
            foreach (var pair in copies) if (pair.Key == null) gone.Add(pair.Key);
            if (gone.Count == 0) return;
            for (int i = 0; i < gone.Count; i++)
            {
                if (copies.TryGetValue(gone[i], out MirrorAvatarCopy dead)) dead.Dispose();
                copies.Remove(gone[i]);
            }
            gone.Clear();
        }
    }
}
