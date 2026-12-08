using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Output
{
    /// <summary>
    /// De donde sale un hechizo: el lienzo emisor y el atril que lo sostiene (atriles14, 2026-12-08). Los hechizos no se afectan a si mismos:
    /// el empuje (<see cref="MagicField"/>, <see cref="WindColumn"/>), el viento que desfija, el fuego, la explosion y el crush
    /// (MagicWorld), el cristal y los cuerpos de tierra (<see cref="OriginCollisionGuard"/>) consultan <see cref="Owns(Transform)"/>.
    /// <para>Antes (KI-183) solo se reconocia el Rigidbody del lienzo y el atril con slot (CanvasEasel) donde estaba acoplado. El caballete de
    /// tutorial lleva el lienzo fijo como hijo, con su propio Rigidbody cinematico, asi que su madera no se reconocia: el viento lo empujaba
    /// y el fuego y el crush de su propio sello lo prendian o lo rompian.</para>
    /// <para>Partes reconocidas:</para>
    /// <list type="bullet">
    /// <item>el cuerpo del lienzo: su PhysicalCanvas, o si no su Rigidbody, o si no el objeto que dibuja;</item>
    /// <item>el atril donde esta acoplado (<see cref="PhysicalCanvas.Easel"/>);</item>
    /// <item>el sosten: el ancestro mas cercano por encima del lienzo que tiene Rigidbody, CanvasEasel, EaselCollisionFilter o ElementReactive,
    /// sea dinamico, cinematico o fijo, siempre que mida como un mueble (<see cref="SpellOriginMath.HolderFits"/>). Asi nunca se excluye
    /// un edificio entero. Un lienzo en la mano no tiene sosten: el jugador sigue recibiendo su propio hechizo.</item>
    /// </list>
    /// Se arma una vez por hechizo; las consultas no generan basura.
    /// </summary>
    public sealed class SpellOrigin
    {
        private readonly Transform body, holder, easel;
        private Collider[] colliders;

        /// <summary>El cuerpo del lienzo emisor (PhysicalCanvas, su Rigidbody o el objeto que dibuja).</summary>
        public Transform Body => body;
        /// <summary>El sosten del lienzo (caballete de tutorial, atril, mueble que lo lleva) o null.</summary>
        public Transform Holder => holder;
        /// <summary>El atril con slot donde esta acoplado, o null.</summary>
        public Transform Easel => easel;

        /// <summary>Origen de un hechizo lanzado desde <paramref name="source"/> (el objeto del lienzo); null si no hay.</summary>
        public static SpellOrigin From(GameObject source) => source != null ? new SpellOrigin(source.transform) : null;

        private SpellOrigin(Transform source)
        {
            var physical = source.GetComponentInParent<PhysicalCanvas>();
            if (physical != null) body = physical.transform;
            else
            {
                var rb = source.GetComponentInParent<Rigidbody>();
                body = rb != null && IsNear(rb.transform, source) ? rb.transform : source;
            }
            easel = physical != null && physical.Easel != null ? physical.Easel.transform : null;
            // Un lienzo en la mano no tiene sosten: el jugador si recibe su propio hechizo (planear, impulsarse).
            holder = Player.PlayerHeld.IsAttachedToAnyPlayer(body) ? null : FindHolder(body.parent);
            if (holder == easel) holder = null;
        }

        /// <summary>El Rigidbody del lienzo puede estar en un ancestro cercano (el objeto que dibuja cuelga del cuerpo del papel).</summary>
        private static bool IsNear(Transform ancestor, Transform child)
        {
            int depth = 0;
            for (var t = child; t != null && depth <= 3; t = t.parent, depth++) if (t == ancestor) return true;
            return false;
        }

        private static Transform FindHolder(Transform from)
        {
            for (var t = from; t != null; t = t.parent)
            {
                if (t.GetComponent<CharacterController>() != null) return null; // nunca el jugador
                bool candidate = t.GetComponent<Rigidbody>() != null || t.GetComponent<CanvasEasel>() != null
                                 || t.GetComponent<EaselCollisionFilter>() != null || t.GetComponent<Reactions.ElementReactive>() != null;
                if (!candidate) continue;
                return SpellOriginMath.HolderFits(SizeOf(t)) ? t : null; // el mas cercano o ninguno: nunca uno mas arriba
            }
            return null;
        }

        private static Vector3 SizeOf(Transform t)
        {
            var cols = t.GetComponentsInChildren<Collider>(true);
            bool any = false;
            var b = new Bounds(t.position, Vector3.zero);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i].isTrigger) continue;
                if (!any) { b = cols[i].bounds; any = true; }
                else b.Encapsulate(cols[i].bounds);
            }
            if (!any)
            {
                var rends = t.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rends.Length; i++)
                {
                    if (!any) { b = rends[i].bounds; any = true; }
                    else b.Encapsulate(rends[i].bounds);
                }
            }
            return b.size;
        }

        /// <summary>True si <paramref name="t"/> es parte del lienzo emisor o de lo que lo sostiene.</summary>
        public bool Owns(Transform t)
        {
            if (t == null) return false;
            return t.IsChildOf(body) || (holder != null && t.IsChildOf(holder)) || (easel != null && t.IsChildOf(easel));
        }

        /// <summary>True si el cuerpo es parte del lienzo emisor o de lo que lo sostiene.</summary>
        public bool Owns(Rigidbody rb) => rb != null && Owns(rb.transform);

        /// <summary>True si el collider es parte del lienzo emisor o de lo que lo sostiene.</summary>
        public bool Owns(Collider c) => c != null && (Owns(c.transform) || Owns(c.attachedRigidbody));

        /// <summary>Caja de todos los colliders solidos del origen (para saber si un cuerpo del hechizo ya se separo).</summary>
        public Bounds Bounds
        {
            get
            {
                var cols = Colliders();
                bool any = false;
                var b = new Bounds(body.position, Vector3.zero);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i] == null || !cols[i].enabled) continue;
                    if (!any) { b = cols[i].bounds; any = true; }
                    else b.Encapsulate(cols[i].bounds);
                }
                return b;
            }
        }

        /// <summary>Ignora (o vuelve a permitir) los choques de <paramref name="col"/> con todo el origen.</summary>
        public void IgnoreCollisions(Collider col, bool ignore)
        {
            if (col == null) return;
            var cols = Colliders();
            for (int i = 0; i < cols.Length; i++)
                if (cols[i] != null && cols[i] != col) Physics.IgnoreCollision(col, cols[i], ignore);
        }

        /// <summary>Colliders solidos del lienzo, el sosten y el atril (se juntan la primera vez que hacen falta).</summary>
        private Collider[] Colliders()
        {
            if (colliders != null) return colliders;
            var list = new System.Collections.Generic.List<Collider>(16);
            Add(list, body);
            if (holder != null) Add(list, holder);
            if (easel != null) Add(list, easel);
            colliders = list.ToArray();
            return colliders;
        }

        private static void Add(System.Collections.Generic.List<Collider> list, Transform root)
        {
            foreach (var c in root.GetComponentsInChildren<Collider>(true))
                if (!c.isTrigger && !list.Contains(c)) list.Add(c);
        }
    }

    /// <summary>Cuentas del origen de un hechizo (atriles14). Logica pura; test en SpellOriginMathTests.</summary>
    public static class SpellOriginMath
    {
        /// <summary>Medida maxima (m) de un sosten: un atril, un caballete o un mueble; un edificio no.</summary>
        public const float MaxHolderSize = 4f;
        /// <summary>Holgura (m) con la que un cuerpo del hechizo se considera separado del atril.</summary>
        public const float ClearMargin = 0.15f;

        /// <summary>True si una caja de esa medida puede ser el sosten del lienzo (ningun lado mayor a <see cref="MaxHolderSize"/>).</summary>
        public static bool HolderFits(Vector3 size)
            => size.x > 0f || size.y > 0f || size.z > 0f
                ? Mathf.Max(size.x, Mathf.Max(size.y, size.z)) <= MaxHolderSize
                : true; // sin colliders ni renderers: no hay nada grande que excluir

        /// <summary>True si el cuerpo del hechizo ya no toca al origen (cajas separadas por mas de <see cref="ClearMargin"/>).</summary>
        public static bool Clear(Bounds spellBody, Bounds origin)
        {
            origin.Expand(ClearMargin * 2f);
            return !origin.Intersects(spellBody);
        }
    }
}
