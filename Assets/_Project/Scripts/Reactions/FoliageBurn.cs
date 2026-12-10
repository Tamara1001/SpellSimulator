using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Follaje de tarjetas que reacciona (arbustos y copas de hojas). Ennegrece TODAS sus partes de hojas con el quemado (el
    /// ElementReactive solo pinta un renderer) y, si el reactivo se rompe al consumirse, explota en hojitas negras
    /// (<see cref="LeafBurst"/>) en vez de partirse en cubos.
    /// <para>follaje-reacciona (2026-12-08): las copas de los arboles ademas se ralean. El viento les arranca hojas, que salen
    /// volando viento abajo, y el fuego las quema (hojitas negras) hasta dejar la copa pelada. Mojadas, gotean
    /// (<see cref="FoliageDrips"/>) y se oscurecen un poco. Despues vuelven a crecer solas (<see cref="FoliageReactionMath"/>), y al
    /// reiniciar el mundo vuelven enteras. El raleo sube la erosion del shader StylizedFoliage (_Erode) y, pelada, la copa apaga
    /// sus renderers.</para>
    /// <para>Presupuesto: nada por cuadro. No hay Update por copa: <see cref="TickAll"/> lo llama MagicWorld a 15 Hz, y una copa
    /// quieta sale enseguida. Solo se repinta cuando algo cambia, y la copa sana vuelve a no tener MaterialPropertyBlock (SRP
    /// batcher). Las particulas son dos sistemas compartidos.</para>
    /// </summary>
    [RequireComponent(typeof(ElementReactive))]
    public class FoliageBurn : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ErodeId = Shader.PropertyToID("_Erode");
        private static readonly List<FoliageBurn> all = new List<FoliageBurn>();
        private static bool resetHooked;

        [SerializeField, Tooltip("Partes de hojas a ennegrecer (cuerpo, tarjetas, hojas sueltas, flores).")]
        private Renderer[] foliage = new Renderer[0];
        [SerializeField, Tooltip("Material de las hojitas que salen volando (atlas de hojas sueltas, recorte de alfa).")]
        private Material leafBurstMaterial;
        [SerializeField, Tooltip("Al romperse (consumido por el fuego) explota en hojitas negras. Apagado en las copas de los arboles.")]
        private bool burstOnBreak = true;

        private ElementReactive reactive;
        private MaterialPropertyBlock block;
        private Color[] baseColors;
        private float[] baseErode;
        private bool initialized;

        private float thin, lastBurn, sinceDamage = 999f, sinceFire = 999f, leafCarry, dripCarry, windPending;
        private Vector3 windDirection = Vector3.forward;
        private bool painted;    // tiene MaterialPropertyBlock puesto
        private bool hidden;
        private bool crownBoundsReady;
        private Bounds crownBounds;
        private float shownBurn = -1f, shownWet = -1f, shownThin = -1f;

        /// <summary>Este follaje reemplaza la rotura en cubos por la explosion de hojas.</summary>
        public bool ReplacesShatter => burstOnBreak;

        /// <summary>Copa de arbol: el viento y el fuego la ralean y vuelve a crecer (los arbustos arden enteros y explotan).</summary>
        public bool ThinsWithElements => !burstOnBreak;

        /// <summary>Raleo de la copa: 0 entera, 1 sin hojas.</summary>
        public float Thinning => thin;

        /// <summary>True si la copa ya no tiene hojas que soltar (pelada).</summary>
        public bool Bare => FoliageReactionMath.Hidden(thin);

        /// <summary>Copas y arbustos activos (para el smoke y el diagnostico).</summary>
        public static IReadOnlyList<FoliageBurn> All => all;

        /// <summary>Color de una parte de hojas segun el quemado: se oscurece rapido al principio y termina casi en carbon.</summary>
        public static Color CharTint(Color baseColor, Color charColor, float burnProgress)
        {
            float t = Mathf.Clamp01(burnProgress);
            t = 1f - (1f - t) * (1f - t); // ease-out: se nota apenas agarra fuego
            Color c = Color.Lerp(baseColor, charColor, t * 0.95f);
            c.a = baseColor.a;
            return c;
        }

        /// <summary>Lo arma el editor (FoliagePrototype / FlammableSetup).</summary>
        public void Configure(Renderer[] parts, Material burstMaterial, bool burst)
        {
            foliage = parts;
            leafBurstMaterial = burstMaterial;
            burstOnBreak = burst;
        }

        /// <summary>Viento sobre la copa en este tick (lo anota ElementPhysics; se aplica en el proximo <see cref="TickAll"/>).</summary>
        public void NoteWind(float intensity, Vector3 direction)
        {
            if (!ThinsWithElements || intensity <= 0f) return;
            windPending += intensity;
            if (direction.sqrMagnitude > 0.0001f) windDirection = direction.normalized;
        }

        /// <summary>Avanza todas las copas y arbustos (lo llama MagicWorld en cada tick, tambien en los clientes de red).</summary>
        public static void TickAll(float dt)
        {
            // optim27a: «Mundo vivo» se lee una vez por tick (RoomRules lee la preferencia), no una por copa.
            bool recovers = LivingWorldMath.FoliageRecovers(Core.RoomRules.LivingWorld);
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var f = all[i];
                if (f == null) { all.RemoveAt(i); continue; }
                f.Step(dt, recovers);
            }
        }

        private void Awake() => Init();

        private void Init()
        {
            if (initialized) return;
            initialized = true;
            reactive = GetComponent<ElementReactive>();
            block = new MaterialPropertyBlock();
            baseColors = new Color[foliage.Length];
            baseErode = new float[foliage.Length];
            for (int i = 0; i < foliage.Length; i++)
            {
                var m = foliage[i] != null ? foliage[i].sharedMaterial : null;
                baseColors[i] = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
                baseErode[i] = m != null && m.HasProperty(ErodeId) ? m.GetFloat(ErodeId) : -1f; // -1: el material no se ralea
            }
            reactive.Reacted += OnReacted;
            if (ThinsWithElements) CrownBounds(); // con los renderers prendidos (pelada, la copa los apaga)
            LeafBurst.Ensure(leafBurstMaterial);
            FoliageDrips.Ensure(leafBurstMaterial);
            if (!resetHooked)
            {
                resetHooked = true;
                MagicWorld.WorldReset += ResetAll;
            }
        }

        private void OnEnable()
        {
            Init();
            if (!all.Contains(this)) all.Add(this);
            shownBurn = -1f; // al reiniciar el mundo el reactivo se reactiva: volver a pintar desde cero
        }

        private void OnDisable() => all.Remove(this);

        private void OnDestroy()
        {
            if (reactive != null) reactive.Reacted -= OnReacted;
        }

        /// <summary>Reinicio del mundo: las copas vuelven enteras y sanas.</summary>
        private static void ResetAll()
        {
            for (int i = 0; i < all.Count; i++) if (all[i] != null) all[i].ResetFoliage();
        }

        private void ResetFoliage()
        {
            thin = 0f; lastBurn = 0f; sinceDamage = 999f; sinceFire = 999f; leafCarry = 0f; dripCarry = 0f; windPending = 0f;
            shownBurn = -1f;
        }

        private void Step(float dt, bool recovers)
        {
            if (reactive == null) return;
            ReactiveState s = reactive.State;
            // follaje18: primero se va el carbon del arbol (tronco y ramas vuelven a su color de a poco); las hojas esperan al tronco
            // limpio (abajo). Lo baja solo el anfitrion: el cliente recibe el quemado ya bajado (NetReactiveSync).
            if (s.Burning) sinceFire = 0f; else sinceFire += dt;
            // optim27a: con «Mundo vivo» en Calmo (recovers = false) ni el carbón se va ni la copa vuelve a crecer (hasta el reinicio).
            if (recovers && ThinsWithElements && s.BurnProgress > 0f && !Net.NetCast.IsClientOnly)
            {
                float faded = FoliageReactionMath.CharFade(s.BurnProgress, sinceFire, s.Burning, dt);
                if (faded < s.BurnProgress && reactive.FadeChar(s.BurnProgress - faded)) s = reactive.State;
            }
            float p = s.BurnProgress;
            if (p < lastBurn) lastBurn = p; // reinicio del reactivo
            if (ThinsWithElements)
            {
                float before = thin;
                if (p > lastBurn) thin = FoliageReactionMath.BurnThin(thin, lastBurn, p);
                float burnt = thin - before;
                if (windPending > 0f) thin = FoliageReactionMath.WindThin(thin, windPending, dt);
                float blown = thin - before - burnt;
                windPending = 0f;
                if (burnt > 0f || blown > 0f)
                {
                    sinceDamage = 0f;
                    if (burnt > 0f) EmitBurnt(burnt);
                    if (blown > 0f) EmitBlown(blown);
                }
                else if (thin > 0f && recovers)
                {
                    // follaje18: el retardo del rebrote cuenta desde que el tronco quedo limpio de carbon.
                    if (FoliageReactionMath.LeavesWait(p)) sinceDamage = 0f;
                    else sinceDamage += dt;
                    thin = FoliageReactionMath.Regrow(thin, sinceDamage, s.Burning, dt);
                }
            }
            lastBurn = p;
            if (s.Wetness >= FoliageReactionMath.DripWetness)
            {
                int drops = FoliageReactionMath.DripsFor(s.Wetness, thin, dt, ref dripCarry);
                if (drops > 0) FoliageDrips.Emit(CrownBounds(), drops);
            }
            else dripCarry = 0f;
            Paint(s);
        }

        /// <summary>Repinta solo si cambio el quemado, la humedad o el raleo. Copa sana: sin MaterialPropertyBlock.</summary>
        private void Paint(ReactiveState s)
        {
            float burn = s.BurnProgress;   // follaje18: las hojas que quedan aclaran con el tronco; las nuevas salen con el tronco limpio
            float wet = s.Wetness;
            if (Mathf.Abs(burn - shownBurn) < 0.01f && Mathf.Abs(wet - shownWet) < 0.02f && Mathf.Abs(thin - shownThin) < 0.004f) return;
            shownBurn = burn; shownWet = wet; shownThin = thin;
            bool hide = ThinsWithElements && FoliageReactionMath.Hidden(thin);
            bool clean = burn <= 0f && wet <= 0.01f && thin <= 0f;
            var profile = reactive.Profile;
            Color charColor = profile != null ? profile.charColor : new Color(0.08f, 0.07f, 0.06f);
            float wetDarkening = profile != null ? profile.wetDarkening : 0.35f;
            for (int i = 0; i < foliage.Length; i++)
            {
                var r = foliage[i];
                if (r == null) continue;
                if (hide != hidden) r.enabled = !hide;
                if (clean)
                {
                    if (painted) r.SetPropertyBlock(null);
                    continue;
                }
                r.GetPropertyBlock(block);
                block.SetColor(BaseColorId, FoliageReactionMath.Wet(CharTint(baseColors[i], charColor, burn), wetDarkening, wet));
                if (ThinsWithElements && baseErode[i] >= 0f) block.SetFloat(ErodeId, FoliageReactionMath.Erode(baseErode[i], thin));
                r.SetPropertyBlock(block);
            }
            hidden = hide;
            painted = !clean;
        }

        private void EmitBlown(float lost)
        {
            int n = FoliageReactionMath.LeavesFor(lost, ref leafCarry);
            if (n <= 0) return;
            Bounds b = CrownBounds();
            LeafBurst.EmitGust(b.center, b.extents, n, windDirection);
        }

        private void EmitBurnt(float lost)
        {
            int n = FoliageReactionMath.LeavesFor(lost, ref leafCarry);
            if (n <= 0) return;
            Bounds b = CrownBounds();
            LeafBurst.Emit(b.center, b.extents, n);
        }

        private void OnReacted(ElementReactive source, ReactionEvents events)
        {
            if (!burstOnBreak || (events & ReactionEvents.Broken) == 0) return;
            Bounds b = Bounds();
            LeafBurst.Emit(b.center, b.extents, Mathf.Clamp(Mathf.RoundToInt(b.extents.sqrMagnitude * 14f), 10, 36));
            Puffs.Emit(Puffs.Kind.Ash, b.center, Mathf.Clamp(b.extents.magnitude * 0.7f, 0.3f, 1.2f), 3);
        }

        /// <summary>Caja de las hojas solas (sin el tronco). Los arboles no se mueven: se calcula una vez.</summary>
        private Bounds CrownBounds()
        {
            if (crownBoundsReady) return crownBounds;
            bool any = false;
            for (int i = 0; i < foliage.Length; i++)
            {
                if (foliage[i] == null) continue;
                if (!any) { crownBounds = foliage[i].bounds; any = true; }
                else crownBounds.Encapsulate(foliage[i].bounds);
            }
            if (!any) crownBounds = reactive.WorldBounds;
            crownBoundsReady = ThinsWithElements; // los arbustos pueden moverse: se recalcula
            return crownBounds;
        }

        private Bounds Bounds()
        {
            Bounds b = reactive.WorldBounds;
            for (int i = 0; i < foliage.Length; i++) if (foliage[i] != null) b.Encapsulate(foliage[i].bounds);
            return b;
        }
    }
}
