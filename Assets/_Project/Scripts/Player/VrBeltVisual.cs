using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Rendering;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Lo que se VE del cinturón (cinturon21, estilo Witch Hat Atelier low-poly): correa de cuero curva con costura y hebilla de
    /// bronce, tres fundas de cuero redondeadas con tapa cosida y botón (cinturon21b) y la miniatura del objeto en una etiqueta redonda
    /// colgada de una argolla (mira a los ojos), frascos de vidrio con
    /// el nivel de tinta de su clase, el grimorio colgado de un aro y, con manos, la notita de gestos metida en la correa.
    /// No tiene lógica: <see cref="VrInventoryBelt"/> la mueve, la tiñe y la resalta. Sin colliders (no estorba a la física ni al rayo).
    /// Materiales URP de Resources (<see cref="RuntimeMaterials"/>: sin el magenta de KI-178). Se puede armar en modo edición para
    /// las capturas del harness.
    /// </summary>
    public sealed class VrBeltVisual
    {
        public const int Hotbar = VrBeltMath.HotbarSlots, InkKinds = 3, InkBase = Hotbar, BookIndex = InkBase + InkKinds,
            NoteIndex = BookIndex + 1, SlotTotal = NoteIndex + 1;

        // Medidas (m).
        private const float StrapHeight = 0.045f, StrapThickness = 0.012f, StrapInset = 0.03f, StrapFrom = -118f, StrapTo = 118f;
        private const int StrapSegments = 28;
        private const float BuckleAngle = 17.5f;
        private const float PouchWidth = 0.085f, PouchHeight = 0.075f, PouchDepth = 0.036f;
        /// <summary>cinturon21b: la funda se angosta hacia abajo y tiene las esquinas y el fondo redondeados.</summary>
        private const float PouchTaper = 0.8f, PouchCorner = 0.012f, PouchBottomRadius = 0.012f;
        /// <summary>Tapa curva: cae por el frente, con costura y botón de bronce.</summary>
        private const float FlapThickness = 0.004f, FlapDrop = 0.034f, FlapBend = 0.011f, FlapOverhang = 0.006f;
        /// <summary>
        /// La etiqueta cuelga de la presilla por una argolla, se apoya en la tapa y mira a los ojos: arriba y 28° hacia
        /// adentro (entre los ~22° de pie y los ~33° sentada del ángulo con que se la ve al bajar la vista).
        /// </summary>
        private const float TagTilt = -28f, TagSize = 0.058f, IconSize = 0.044f;
        /// <summary>Alto del centro de la etiqueta sobre la tapa: lo justo para que el borde de adentro, inclinado, no la atraviese.</summary>
        private const float TagLift = 0.016f;
        /// <summary>Centro de la etiqueta hacia afuera: el borde de adentro queda justo delante de la presilla (no la atraviesa) y el de afuera asoma sobre el frente.</summary>
        private const float TagForward = 0.0195f;
        public const float FlaskHeight = 0.07f, FlaskWidth = 0.034f;

        public static readonly Color Leather = new Color(0.42f, 0.25f, 0.14f);
        public static readonly Color LeatherDark = new Color(0.3f, 0.17f, 0.1f);
        public static readonly Color Brass = new Color(0.86f, 0.66f, 0.3f);
        private static readonly Color Stitch = new Color(0.86f, 0.74f, 0.52f);
        private static readonly Color Parchment = new Color(0.93f, 0.87f, 0.72f);
        private static readonly Color Glass = new Color(0.78f, 0.88f, 0.92f);
        private static readonly Color Cork = new Color(0.72f, 0.55f, 0.36f);
        private static readonly Color BookCover = new Color(0.45f, 0.16f, 0.14f);
        private static readonly Color Pages = new Color(0.95f, 0.91f, 0.8f);
        private static readonly Color Wax = new Color(0.68f, 0.12f, 0.1f);
        private static readonly Color Glow = new Color(1f, 0.86f, 0.4f);

        /// <summary>Raíz del cinturón (la mueve el cinturón cada cuadro: centro de la correa, girada con el cuerpo).</summary>
        public Transform Root { get; }
        /// <summary>Punto de cada ranura (lo que se agarra), hijo de la raíz; +Z hacia afuera.</summary>
        public readonly Transform[] Pivots = new Transform[SlotTotal];
        /// <summary>Cuerpo de cada funda (se tiñe: vacía, llena, resaltada).</summary>
        public readonly Renderer[] Pouches = new Renderer[Hotbar];
        public readonly Material[] IconMaterials = new Material[Hotbar];
        public readonly GameObject[] Icons = new GameObject[Hotbar];
        /// <summary>
        /// cinturon22: maqueta 3D del objeto guardado, apoyada en la etiqueta (sus mallas y materiales, achicados). Null si la funda está
        /// vacía o el objeto no tiene nada que dibujar (entonces queda la miniatura).
        /// </summary>
        public readonly GameObject[] Models = new GameObject[Hotbar];
        /// <summary>Lo más largo que mide la maqueta (m): entra en la etiqueta de 5,8 cm.</summary>
        public const float ModelLongest = 0.052f;
        private const float ModelMiddle = 0.04f, ModelShortest = 0.03f, ModelGap = 0.002f;
        private readonly GameObject[] modelItems = new GameObject[Hotbar];
        /// <summary>cinturon24: fantasma dorado de la herramienta en la funda donde se guardaría al soltarla.</summary>
        public GameObject Ghost { get; private set; }
        private GameObject ghostItem;
        private int ghostSlot = -1;
        private readonly Transform[] tags = new Transform[Hotbar];
        private static readonly List<MeshFilter> modelFilters = new List<MeshFilter>(16);
        /// <summary>Aro que se enciende al acercar la mano (fundas y frascos).</summary>
        public readonly GameObject[] HoverRings = new GameObject[SlotTotal];
        public GameObject BookVisual { get; private set; }
        public Renderer BookCoverRenderer { get; private set; }
        public GameObject NoteVisual { get; private set; }
        /// <summary>Frasco que se lleva en la mano (raíz propia, no cuelga del cinturón).</summary>
        public Transform HeldFlask { get; private set; }

        private readonly Transform[] liquids = new Transform[InkKinds + 1];
        private readonly Transform[] glasses = new Transform[InkKinds + 1];
        private readonly Renderer[] liquidRenderers = new Renderer[InkKinds + 1];
        private readonly List<Object> owned = new List<Object>(48);
        private readonly Dictionary<Color, Material> shared = new Dictionary<Color, Material>();
        private Mesh strapMesh, stitchTop, stitchBottom, ringMesh, smallRingMesh, tinyRingMesh, pouchMesh, flapMesh, flapStitchMesh;
        private Transform buckle;
        private float reach = -1f;

        public VrBeltVisual(float initialReach)
        {
            Root = new GameObject("VrInventoryBelt").transform;
            ringMesh = Own(VrBeltMeshes.Torus(0.036f, 0.003f, 20, 6, "VrBeltRing"));
            smallRingMesh = Own(VrBeltMeshes.Torus(0.016f, 0.0035f, 14, 6, "VrBeltBookRing"));
            tinyRingMesh = Own(VrBeltMeshes.Torus(0.0055f, 0.0013f, 10, 5, "VrBeltTagRing"));
            BuildPouchMeshes();
            BuildStrap();
            for (int i = 0; i < Hotbar; i++) BuildPouch(i);
            for (int k = 0; k < InkKinds; k++) BuildFlask(k, Pivot(InkBase + k, "Ink" + k), (InkKind)k);
            BuildBook();
            BuildNote();
            var held = new GameObject("VrHeldFlask").transform;
            HeldFlask = held;
            BuildFlaskParts(held, InkKinds, InkKindInfo.Color((InkKind)0));
            held.gameObject.SetActive(false);
            Layout(initialReach);
        }

        /// <summary>
        /// Acomoda todo para ese radio (postura): la correa se rearma solo si el radio cambió. Los frascos se ubican aparte
        /// (<see cref="PlaceFlask"/>): solo se ven los que tienen cartuchos, uno al lado del otro.
        /// </summary>
        public void Layout(float newReach)
        {
            if (Mathf.Abs(newReach - reach) < 0.001f) return;
            reach = newReach;
            float inner = reach - StrapInset;
            VrBeltMeshes.FillArc(strapMesh, inner, StrapHeight, StrapThickness, StrapFrom, StrapTo, StrapSegments);
            float outer = inner + StrapThickness;
            VrBeltMeshes.FillArc(stitchTop, outer, 0.0025f, 0.0015f, StrapFrom + 2f, StrapTo - 2f, StrapSegments);
            VrBeltMeshes.FillArc(stitchBottom, outer, 0.0025f, 0.0015f, StrapFrom + 2f, StrapTo - 2f, StrapSegments);
            buckle.localPosition = VrBeltMath.SlotOffset(BuckleAngle, 0f, outer + 0.003f);
            for (int i = 0; i < Hotbar; i++) Place(i, VrBeltMath.HotbarAngle(i), VrBeltMath.HolsterDrop);
            for (int k = 0; k < InkKinds; k++) PlaceFlask(k, k);
            Place(BookIndex, VrBeltMath.BookAngle, VrBeltMath.BookDrop);
            Place(NoteIndex, VrBeltMath.NoteAngle, VrBeltMath.NoteDrop);
        }

        /// <summary>Pone el frasco de esa clase en el lugar <paramref name="order"/> de la cadera derecha.</summary>
        public void PlaceFlask(int kind, int order) => Place(InkBase + kind, VrBeltMath.InkAngle(order), VrBeltMath.FlaskDrop);

        /// <summary>Nivel de tinta (0..1) del frasco de esa clase; <see cref="InkKinds"/> = el frasco de la mano.</summary>
        public void SetFlask(int index, float level, Color ink)
        {
            float liquidHeight = Mathf.Clamp01(level) * FlaskHeight;
            float bottom = -FlaskHeight * 0.5f;
            Transform liquid = liquids[index], glass = glasses[index];
            liquid.gameObject.SetActive(liquidHeight > 0.0005f);
            liquid.localScale = new Vector3(FlaskWidth, liquidHeight * 0.5f, FlaskWidth);
            liquid.localPosition = new Vector3(0f, bottom + liquidHeight * 0.5f, 0f);
            float glassHeight = FlaskHeight - liquidHeight;
            glass.gameObject.SetActive(glassHeight > 0.0005f);
            glass.localScale = new Vector3(FlaskWidth, glassHeight * 0.5f, FlaskWidth);
            glass.localPosition = new Vector3(0f, bottom + liquidHeight + glassHeight * 0.5f, 0f);
            liquidRenderers[index].sharedMaterial.color = ink;
        }

        /// <summary>
        /// Pone en la etiqueta de la funda <paramref name="slot"/> la maqueta de <paramref name="item"/> (null = vacía). Se arma solo
        /// si cambió el objeto; usa sus mallas y materiales tal cual (los mismos que ya se ven en el mundo, sin RenderTexture: anda
        /// igual en el visor). Devuelve true si hay maqueta.
        /// </summary>
        public bool SetModel(int slot, GameObject item)
        {
            if (modelItems[slot] == item && (item == null || Models[slot] != null)) return Models[slot] != null;
            Kill(Models[slot]);
            Models[slot] = null;
            modelItems[slot] = item;
            if (item != null) Models[slot] = BuildModel(item, tags[slot], null);
            return Models[slot] != null;
        }

        /// <summary>
        /// cinturon24: muestra en la funda <paramref name="slot"/> el fantasma de <paramref name="item"/> (la misma maqueta, toda dorada
        /// y sin sombra), para que se vea dónde se va a guardar al soltar. Slot -1 o item null lo esconde. Se arma una vez por objeto.
        /// </summary>
        public void ShowGhost(int slot, GameObject item)
        {
            if (slot < 0 || slot >= Hotbar || item == null)
            {
                if (Ghost != null && Ghost.activeSelf) Ghost.SetActive(false);
                ghostSlot = -1;
                return;
            }
            if (ghostItem != item || Ghost == null)
            {
                Kill(Ghost);
                ghostItem = item;
                ghostSlot = -1;
                Ghost = BuildModel(item, tags[slot], SharedUnlit(Glow));
                if (Ghost == null) return;
                Ghost.name = "Ghost";
            }
            if (ghostSlot != slot)
            {
                Ghost.transform.SetParent(tags[slot], false);
                ghostSlot = slot;
            }
            if (!Ghost.activeSelf) Ghost.SetActive(true);
        }

        public void Destroy()
        {
            Kill(Root != null ? Root.gameObject : null);
            Kill(HeldFlask != null ? HeldFlask.gameObject : null);
            for (int i = 0; i < owned.Count; i++) Kill(owned[i]);
            owned.Clear();
            shared.Clear();
        }

        // ---------------------------------------------------------------- armado

        private void BuildStrap()
        {
            strapMesh = Own(new Mesh { name = "VrBeltStrap" });
            stitchTop = Own(new Mesh { name = "VrBeltStitchTop" });
            stitchBottom = Own(new Mesh { name = "VrBeltStitchBottom" });
            MeshPart("Strap", Root, strapMesh, Vector3.zero, Quaternion.identity, Shared(Leather));
            MeshPart("StitchTop", Root, stitchTop, new Vector3(0f, StrapHeight * 0.5f - 0.006f, 0f), Quaternion.identity, Shared(Stitch));
            MeshPart("StitchBottom", Root, stitchBottom, new Vector3(0f, -StrapHeight * 0.5f + 0.006f, 0f), Quaternion.identity, Shared(Stitch));

            // Hebilla de bronce: marco, pasador y la punta de la correa que asoma.
            buckle = new GameObject("Buckle").transform;
            buckle.SetParent(Root, false);
            buckle.localRotation = Quaternion.Euler(0f, BuckleAngle, 0f);
            Material brass = Shared(Brass);
            Box(buckle, new Vector3(0.007f, 0.056f, 0.006f), new Vector3(-0.0215f, 0f, 0f), brass);
            Box(buckle, new Vector3(0.007f, 0.056f, 0.006f), new Vector3(0.0215f, 0f, 0f), brass);
            Box(buckle, new Vector3(0.05f, 0.007f, 0.006f), new Vector3(0f, 0.0245f, 0f), brass);
            Box(buckle, new Vector3(0.05f, 0.007f, 0.006f), new Vector3(0f, -0.0245f, 0f), brass);
            Box(buckle, new Vector3(0.036f, 0.004f, 0.004f), new Vector3(0f, 0f, 0.003f), brass); // pasador
            Box(buckle, new Vector3(0.05f, StrapHeight * 0.92f, 0.004f), new Vector3(0.045f, 0f, -0.002f), Shared(LeatherDark)); // punta
        }

        /// <summary>Mallas de las fundas (las tres usan las mismas): cuerpo, tapa y la costura de la tapa.</summary>
        private void BuildPouchMeshes()
        {
            pouchMesh = Own(VrBeltMeshes.Pouch(PouchWidth, PouchHeight, PouchDepth, PouchTaper, PouchCorner, PouchBottomRadius, 3, 3, 3,
                "VrBeltPouch"));
            float flapWidth = PouchWidth + FlapOverhang, flapDepth = PouchDepth + FlapOverhang, flapTop = PouchHeight * 0.5f + FlapThickness * 0.5f;
            flapMesh = Own(VrBeltMeshes.Flap(flapWidth, flapDepth, flapTop, FlapDrop, FlapBend, FlapThickness, 0f, 4, 2, "VrBeltFlap"));
            // Costura: una tira finita encima de la tapa (se pone dos veces, a cada lado).
            flapStitchMesh = Own(VrBeltMeshes.Flap(0.0018f, flapDepth, flapTop, FlapDrop - 0.004f, FlapBend, 0.0012f,
                FlapThickness * 0.5f + 0.0004f, 4, 2, "VrBeltFlapStitch"));
        }

        private void BuildPouch(int i)
        {
            Transform pivot = Pivot(i, "Slot" + (i + 1));
            // Un solo cuero para el cuerpo y la tapa (el material es de la funda: el cinturón lo aclara al resaltarla).
            Material leather = OwnMaterial(RuntimeMaterials.Lit(Leather, "VrBeltPouch"));
            var body = new GameObject("Pouch");
            body.transform.SetParent(pivot, false);
            body.AddComponent<MeshFilter>().sharedMesh = pouchMesh;
            Pouches[i] = body.AddComponent<MeshRenderer>();
            Pouches[i].sharedMaterial = leather;
            NoShadows(Pouches[i]);
            MeshPart("Flap", pivot, flapMesh, Vector3.zero, Quaternion.identity, leather);
            float stitchX = (PouchWidth + FlapOverhang) * 0.5f - 0.006f;
            MeshPart("FlapStitchL", pivot, flapStitchMesh, new Vector3(-stitchX, 0f, 0f), Quaternion.identity, Shared(Stitch));
            MeshPart("FlapStitchR", pivot, flapStitchMesh, new Vector3(stitchX, 0f, 0f), Quaternion.identity, Shared(Stitch));
            // Botón de bronce abajo en el frente de la tapa (cierra sobre el cuerpo).
            float flapFront = (PouchDepth + FlapOverhang) * 0.5f + FlapThickness * 0.5f;
            float buttonY = PouchHeight * 0.5f - FlapDrop + 0.008f;
            GameObject button = Cylinder(pivot, new Vector3(0.012f, 0.0016f, 0.012f), new Vector3(0f, buttonY, flapFront + 0.0015f), Shared(Brass));
            button.name = "Button";
            button.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Presilla que la cuelga de la correa.
            Box(pivot, new Vector3(0.024f, 0.056f, 0.006f), new Vector3(0f, 0.05f, -0.01f), Shared(LeatherDark));

            // Etiqueta de frente a los ojos: colgada de la presilla por una argolla en su borde de adentro, apoyada en la tapa.
            var top = new GameObject("Tag").transform;
            top.SetParent(pivot, false);
            tags[i] = top;
            top.localPosition = new Vector3(0f, PouchHeight * 0.5f + FlapThickness + TagLift, TagForward);
            top.localRotation = Quaternion.Euler(TagTilt, 0f, 0f);
            Cylinder(top, new Vector3(TagSize, 0.0015f, TagSize), Vector3.zero, Shared(Brass));
            Cylinder(top, new Vector3(TagSize - 0.009f, 0.0013f, TagSize - 0.009f), new Vector3(0f, 0.0006f, 0f), Shared(Parchment));
            var tagRing = new GameObject("TagRing");
            tagRing.transform.SetParent(top, false);
            tagRing.transform.localPosition = new Vector3(0f, 0f, -TagSize * 0.5f - 0.003f);
            tagRing.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // agujero hacia X: la argolla pasa por el borde de adentro
            tagRing.AddComponent<MeshFilter>().sharedMesh = tinyRingMesh;
            var tagRingRenderer = tagRing.AddComponent<MeshRenderer>();
            tagRingRenderer.sharedMaterial = Shared(Brass);
            NoShadows(tagRingRenderer);

            GameObject icon = GameObject.CreatePrimitive(PrimitiveType.Quad);
            icon.name = "Icon" + (i + 1);
            RemoveCollider(icon);
            icon.transform.SetParent(top, false);
            icon.transform.localPosition = new Vector3(0f, 0.0021f, 0f);
            icon.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // la cara visible mira a +Y; el arriba de la imagen, hacia afuera
            icon.transform.localScale = Vector3.one * IconSize;
            var material = OwnMaterial(new Material(Shader.Find("Sprites/Default")) { name = "VrBeltIcon" });
            var rend = icon.GetComponent<Renderer>();
            rend.sharedMaterial = material;
            NoShadows(rend);
            IconMaterials[i] = material;
            Icons[i] = icon;

            HoverRings[i] = Ring(top, ringMesh, new Vector3(0f, 0.0025f, 0f), Quaternion.Euler(90f, 0f, 0f));
        }

        private void BuildFlask(int k, Transform pivot, InkKind kind)
        {
            BuildFlaskParts(pivot, k, InkKindInfo.Color(kind));
            // Funda de cuero en la mitad y lengüeta hasta la correa.
            Cylinder(pivot, new Vector3(FlaskWidth + 0.005f, 0.006f, FlaskWidth + 0.005f), new Vector3(0f, 0.012f, 0f), Shared(Leather));
            Box(pivot, new Vector3(0.014f, 0.04f, 0.004f), new Vector3(0f, 0.035f, -FlaskWidth * 0.5f - 0.003f), Shared(Leather));
            HoverRings[InkBase + k] = Ring(pivot, smallRingMesh, new Vector3(0f, FlaskHeight * 0.5f + 0.004f, 0f), Quaternion.Euler(90f, 0f, 0f), 1.6f);
        }

        /// <summary>Vidrio (arriba) y tinta (abajo) de alto fijo, cuello y corcho. <paramref name="index"/> = lugar en los arreglos.</summary>
        private void BuildFlaskParts(Transform parent, int index, Color ink)
        {
            GameObject liquid = Cylinder(parent, Vector3.one * FlaskWidth, Vector3.zero, null);
            liquid.name = "Ink";
            liquidRenderers[index] = liquid.GetComponent<Renderer>();
            liquidRenderers[index].sharedMaterial = OwnMaterial(RuntimeMaterials.Lit(ink, "VrBeltInk"));
            liquids[index] = liquid.transform;
            GameObject glass = Cylinder(parent, Vector3.one * FlaskWidth, Vector3.zero, Shared(Glass));
            glass.name = "Glass";
            glasses[index] = glass.transform;
            float top = FlaskHeight * 0.5f;
            Cylinder(parent, new Vector3(0.016f, 0.006f, 0.016f), new Vector3(0f, top + 0.006f, 0f), Shared(Glass));
            Cylinder(parent, new Vector3(0.018f, 0.006f, 0.018f), new Vector3(0f, top + 0.016f, 0f), Shared(Cork));
            SetFlask(index, 1f, ink);
        }

        private void BuildBook()
        {
            Transform pivot = Pivot(BookIndex, "Book");
            BookVisual = new GameObject("BookVisual");
            Transform book = BookVisual.transform;
            book.SetParent(pivot, false);
            GameObject cover = Box(book, new Vector3(0.10f, 0.13f, 0.03f), Vector3.zero, null);
            BookCoverRenderer = cover.GetComponent<Renderer>();
            BookCoverRenderer.sharedMaterial = OwnMaterial(RuntimeMaterials.Lit(BookCover, "VrBeltBook"));
            Box(book, new Vector3(0.092f, 0.122f, 0.032f), new Vector3(0.004f, 0f, 0f), Shared(Pages));
            Box(book, new Vector3(0.012f, 0.132f, 0.034f), new Vector3(-0.05f, 0f, 0f), Shared(LeatherDark));
            Box(book, new Vector3(0.014f, 0.03f, 0.036f), new Vector3(0.05f, 0f, 0f), Shared(Brass)); // broche
            // Aro de bronce que lo cuelga de la correa.
            var ring = new GameObject("BookRing");
            ring.transform.SetParent(book, false);
            ring.transform.localPosition = new Vector3(-0.035f, 0.065f + 0.014f, 0f);
            ring.AddComponent<MeshFilter>().sharedMesh = smallRingMesh;
            var rend = ring.AddComponent<MeshRenderer>();
            rend.sharedMaterial = Shared(Brass);
            NoShadows(rend);
        }

        private void BuildNote()
        {
            Transform pivot = Pivot(NoteIndex, "GestureNote");
            NoteVisual = new GameObject("NoteVisual");
            Transform note = NoteVisual.transform;
            note.SetParent(pivot, false);
            // Metida en la correa, asoma por arriba inclinada hacia los ojos.
            note.localRotation = Quaternion.Euler(25f, 0f, 6f);
            Box(note, new Vector3(0.075f, 0.095f, 0.003f), Vector3.zero, Shared(Parchment));
            Box(note, new Vector3(0.075f, 0.002f, 0.0036f), new Vector3(0f, 0.012f, 0f), Shared(Stitch)); // doblez
            Cylinder(note, new Vector3(0.02f, 0.0015f, 0.02f), new Vector3(0f, 0.025f, -0.002f), Shared(Wax))
                .transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // sello de lacre, del lado de los ojos
        }

        // ---------------------------------------------------------------- piezas

        private Transform Pivot(int index, string name)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(Root, false);
            Pivots[index] = pivot;
            return pivot;
        }

        private void Place(int index, float angle, float drop)
        {
            Transform pivot = Pivots[index];
            pivot.localPosition = VrBeltMath.SlotOffset(angle, drop, reach);
            pivot.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        private GameObject Ring(Transform parent, Mesh mesh, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            var ring = new GameObject("HoverRing");
            ring.transform.SetParent(parent, false);
            ring.transform.localPosition = position;
            ring.transform.localRotation = rotation;
            ring.transform.localScale = Vector3.one * scale;
            ring.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = ring.AddComponent<MeshRenderer>();
            rend.sharedMaterial = SharedUnlit(Glow);
            NoShadows(rend);
            ring.SetActive(false);
            return ring;
        }

        /// <summary>
        /// Copia las mallas visibles del objeto (aunque esté desactivado por estar guardado) bajo la etiqueta: el eje más largo a lo
        /// ancho, el más corto hacia los ojos, achicado para entrar en la etiqueta y apoyado sobre ella. Null si no hay mallas.
        /// </summary>
        private GameObject BuildModel(GameObject item, Transform tag, Material solid)
        {
            item.GetComponentsInChildren(true, modelFilters);
            Matrix4x4 toItem = item.transform.worldToLocalMatrix;
            var bounds = new Bounds();
            bool any = false;
            for (int i = modelFilters.Count - 1; i >= 0; i--)
            {
                MeshFilter mf = modelFilters[i];
                if (!Drawable(mf, item.transform)) { modelFilters.RemoveAt(i); continue; }
                Matrix4x4 m = toItem * mf.transform.localToWorldMatrix;
                Bounds b = mf.sharedMesh.bounds;
                for (int c = 0; c < 8; c++)
                {
                    var corner = new Vector3((c & 1) == 0 ? b.min.x : b.max.x, (c & 2) == 0 ? b.min.y : b.max.y, (c & 4) == 0 ? b.min.z : b.max.z);
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            if (!any || bounds.size.sqrMagnitude < 1e-10f) { modelFilters.Clear(); return null; }

            Vector3 size = bounds.size;
            VrBeltMath.SortAxes(size, out Vector3 longest, out Vector3 middle, out Vector3 shortest);
            float lengthLong = Vector3.Scale(size, longest).magnitude, lengthShort = Vector3.Scale(size, shortest).magnitude;
            float scale = VrBeltMath.FitScale(lengthLong, Vector3.Scale(size, middle).magnitude, lengthShort, ModelLongest, ModelMiddle, ModelShortest);
            // El medio hacia afuera (Z de la etiqueta), el corto hacia los ojos (Y): el largo queda a lo ancho.
            Quaternion align = Quaternion.Inverse(Quaternion.LookRotation(middle, shortest));
            float lift = lengthShort * 0.5f * scale + ModelGap;
            var frame = new GameObject("Model").transform;
            frame.SetParent(tag, false);
            frame.localRotation = align;
            frame.localScale = Vector3.one * scale;
            frame.localPosition = new Vector3(0f, lift, 0f) - align * (bounds.center * scale);
            foreach (MeshFilter mf in modelFilters)
            {
                Matrix4x4 m = toItem * mf.transform.localToWorldMatrix;
                var part = new GameObject(mf.name);
                part.transform.SetParent(frame, false);
                part.transform.localPosition = m.GetColumn(3);
                part.transform.localRotation = m.rotation;
                part.transform.localScale = m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var rend = part.AddComponent<MeshRenderer>();
                if (solid == null) rend.sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                else
                {
                    // Fantasma: el mismo color en todas las submallas.
                    var mats = new Material[Mathf.Max(1, mf.sharedMesh.subMeshCount)];
                    for (int k = 0; k < mats.Length; k++) mats[k] = solid;
                    rend.sharedMaterials = mats;
                }
                NoShadows(rend);
            }
            modelFilters.Clear();
            return frame.gameObject;
        }

        /// <summary>Malla que el objeto dibuja de verdad: renderer prendido, sin el casco del contorno de apuntado y sin partes apagadas a propósito.</summary>
        private static bool Drawable(MeshFilter mf, Transform item)
        {
            if (mf == null || mf.sharedMesh == null || mf.name == OutlineHighlight.HullName) return false;
            // El objeto guardado está apagado entero: solo cuentan las partes apagadas debajo de él.
            for (Transform t = mf.transform; t != null && t != item; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            var r = mf.GetComponent<MeshRenderer>();
            return r != null && r.enabled && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                && r.sharedMaterial != null;
        }

        private void MeshPart(string name, Transform parent, Mesh mesh, Vector3 position, Quaternion rotation, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = material;
            NoShadows(rend);
        }

        private GameObject Box(Transform parent, Vector3 size, Vector3 position, Material material)
            => Primitive(PrimitiveType.Cube, parent, size, position, material);

        /// <summary>Cilindro de diámetro x/z y medio alto y (como la primitiva de Unity, que mide 2 de alto).</summary>
        private GameObject Cylinder(Transform parent, Vector3 scale, Vector3 position, Material material)
            => Primitive(PrimitiveType.Cylinder, parent, scale, position, material);

        private GameObject Primitive(PrimitiveType type, Transform parent, Vector3 scale, Vector3 position, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            RemoveCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            NoShadows(rend);
            // Siempre un material propio de Resources: el por defecto de CreatePrimitive sale magenta en Quest (KI-178).
            rend.sharedMaterial = material != null ? material : RuntimeMaterials.SharedLit;
            return go;
        }

        private Material Shared(Color color)
        {
            if (!shared.TryGetValue(color, out Material material))
            {
                material = OwnMaterial(RuntimeMaterials.Lit(color, "VrBelt"));
                shared[color] = material;
            }
            return material;
        }

        private Material SharedUnlit(Color color)
        {
            Color key = new Color(color.r, color.g, color.b, 0.5f); // otra clave que la de Lit con el mismo color
            if (!shared.TryGetValue(key, out Material material))
            {
                material = OwnMaterial(RuntimeMaterials.Unlit(color, "VrBeltGlow"));
                shared[key] = material;
            }
            return material;
        }

        private Material OwnMaterial(Material material) { owned.Add(material); return material; }
        private Mesh Own(Mesh mesh) { owned.Add(mesh); return mesh; }

        private static void NoShadows(Renderer rend)
        {
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private static void RemoveCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            col.enabled = false;
            Kill(col);
        }

        private static void Kill(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }
    }
}
