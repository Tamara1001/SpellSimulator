using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Glyphs;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.Learning
{
    /// <summary>Grimorio (ver Grimoire.cs): parte «Build».</summary>
    public partial class Grimoire
    {
        // ---------------------------------------------------------------- construccion

        private void Build()
        {
            root = new GameObject("Grimoire").transform;
            root.SetParent(transform, false);
            // Cuerpo cinematico: el movedor lo lleva con MovePosition/MoveRotation (DriveKinematic) y nunca cae.
            body = root.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = false;
            body.useGravity = false;
            body.mass = BookMass;
            body.linearDamping = BookLinearDamping;
            body.angularDamping = BookAngularDamping;
            body.interpolation = RigidbodyInterpolation.None;
            body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            for (int side = 0; side < 2; side++) BuildHalf(side);
            BuildSpine();
            BuildRibbon();

            EnsureButtonCapacity(ButtonPool);
            labels = new TextMeshPro[LabelPool];
            for (int i = 0; i < LabelPool; i++)
            {
                labels[i] = GrimoireTexts.MakeText("Texto" + i, root, new Vector2(0.1f, 0.02f), SmallSize, TextAlignmentOptions.Center, GrimoireTexts.Ink);
                labels[i].enableAutoSizing = true;
                labels[i].gameObject.SetActive(false);
            }
            ornaments = new Transform[OrnamentPool];
            for (int i = 0; i < OrnamentPool; i++)
            {
                ornaments[i] = Quad("Filigrana" + i, root, Vector3.zero, Vector2.one, ornamentMaterial);
                ornaments[i].gameObject.SetActive(false);
            }
        }

        private void EnsureButtonCapacity(int capacity)
        {
            int previous = buttons?.Length ?? 0;
            if (previous >= capacity) return;
            Array.Resize(ref buttons, capacity);
            for (int i = previous; i < capacity; i++)
            {
                var go = new GameObject("Boton" + i, typeof(BoxCollider));
                go.transform.SetParent(root, false);
                buttons[i] = go.AddComponent<GrimoireButton>();
                buttons[i].Build(goldMaterial, buttonMaterial, buttonHoverMaterial);
                go.SetActive(false);
            }
        }

        /// <summary>
        /// Una mitad del libro abierto: pagina (lienzo o pergamino), pila de hojas, tapa de cuero con cantoneras,
        /// textos y zona de agarre. Gira unos grados sobre el lomo para que el libro haga una V.
        /// </summary>
        private void BuildHalf(int side)
        {
            float sign = side == Left ? -1f : 1f;
            var half = new GameObject(side == Left ? "MitadIzquierda" : "MitadDerecha").transform;
            half.SetParent(root, false);
            half.localRotation = Quaternion.Euler(0f, sign * SpreadAngle, 0f);

            var page = new GameObject(side == Left ? "PaginaIzquierda" : "PaginaDerecha").transform;
            page.SetParent(half, false);
            page.localPosition = new Vector3(sign * HalfW, 0f, 0f);
            pages[side] = page;

            // Hoja de arriba: la izquierda es un lienzo (glifo animado), la derecha pergamino.
            Transform sheet = Quad("Hoja", page, new Vector3(0f, 0f, -0.0003f), new Vector2(PageWidth, PageHeight),
                side == Left ? pageMaterial : (pageRightMaterial != null ? pageRightMaterial : pageMaterial));
            if (side == Left)
            {
                bool parchmentShader = pageMaterial != null && pageMaterial.HasProperty("_Parchment");
                Color pageBackground = parchmentShader ? Color.white : parchment;
                // Con el objeto inactivo se prepara la textura ANTES de Awake: sin esto el lienzo salia de ~140x180 px
                // (resolucion x escala de la pagina en metros) y la tinta se veia pixelada. 1024x1024 sobre 27x36 cm.
                sheet.gameObject.SetActive(false);
                leftCanvas = sheet.gameObject.AddComponent<DrawingCanvas>();
                leftCanvas.Prepare(PageTextureSize, brushMaterial, pageBackground, 0.02f, EmissionSide.AwayFromViewer);
                sheet.gameObject.SetActive(true);
                leftCanvas.Configure(brushMaterial, pageBackground, 0.02f);
            }

            // Pila de hojas: capas finas alternando tono, cada una un poco mas chica hacia el canto (se ve en los bordes).
            const int Layers = 6;
            float layer = StackDepth / Layers;
            for (int i = 0; i < Layers; i++)
            {
                float inset = i * 0.0011f;
                Transform slab = Box("Hojas" + i, half, new Vector3(sign * (HalfW - inset / 2f), 0f, layer * (i + 0.5f)),
                    new Vector3(PageWidth - inset, PageHeight - inset * 1.4f, layer * 0.92f), edgeMaterial);
                if (i % 2 == 1) Tint(slab, new Color(0.82f, 0.75f, 0.6f));
            }

            // Tapa de cuero (sobresale de las hojas) y cantoneras doradas en las esquinas de afuera.
            float coverW = PageWidth + CoverMargin, coverH = PageHeight + 2f * CoverMargin;
            float coverZ = StackDepth + CoverThickness / 2f;
            Box("Tapa", half, new Vector3(sign * coverW / 2f, 0f, coverZ), new Vector3(coverW, coverH, CoverThickness), coverMaterial);
            float ox = sign * coverW, oy = coverH / 2f;
            for (int k = -1; k <= 1; k += 2)
            {
                float y = k * oy;
                Box("Cantonera", half, new Vector3(ox - sign * 0.022f, y - k * 0.0035f, coverZ), new Vector3(0.044f, 0.007f, CoverThickness + 0.003f), goldMaterial);
                Box("Cantonera", half, new Vector3(ox - sign * 0.0035f, y - k * 0.022f, coverZ), new Vector3(0.007f, 0.044f, CoverThickness + 0.003f), goldMaterial);
                Box("Remache", half, new Vector3(ox - sign * 0.0075f, y - k * 0.0075f, coverZ), new Vector3(0.008f, 0.008f, CoverThickness + 0.004f), goldMaterial);
            }
            // Filete dorado a lo largo del borde de afuera de la tapa.
            Box("Filete", half, new Vector3(ox - sign * 0.0035f, 0f, coverZ), new Vector3(0.0022f, coverH - 0.1f, CoverThickness + 0.0015f), goldMaterial);
            // Emblema en la contratapa (se ve al girar el libro).
            Transform emblem = Quad("Emblema", half, new Vector3(sign * coverW / 2f, 0f, StackDepth + CoverThickness + 0.0006f), new Vector2(0.17f, 0.17f), emblemMaterial);
            emblem.localRotation = Quaternion.Euler(0f, 180f, 0f);

            if (side == Right)
            {
                // Cierre: correa de cuero con hebilla dorada en el borde de afuera.
                Box("Correa", half, new Vector3(coverW + 0.016f, 0f, coverZ), new Vector3(0.036f, 0.034f, 0.004f), buttonMaterial);
                Box("Hebilla", half, new Vector3(coverW + 0.03f, 0f, coverZ), new Vector3(0.01f, 0.044f, 0.009f), goldMaterial);
            }

            // Textos fijos de la pagina: titulo y cuerpo (los demas salen del pool).
            titles[side] = GrimoireTexts.MakeText("Titulo", page, new Vector2(ContentWidth, 0.04f), TitleSize, TextAlignmentOptions.Center, GrimoireTexts.Ink);
            titles[side].rectTransform.localPosition = new Vector3(0f, TitleY, -0.0012f);
            titles[side].enableAutoSizing = true;
            titles[side].fontSizeMax = TitleSize;
            titles[side].fontSizeMin = TitleSize * 0.6f;
            titles[side].textWrappingMode = TextWrappingModes.NoWrap;
            bodies[side] = GrimoireTexts.MakeText("Cuerpo", page, new Vector2(ContentWidth, BodyTop - BodyBottom), BodySize, TextAlignmentOptions.TopLeft, GrimoireTexts.Ink);
            bodies[side].enableAutoSizing = true;

            // Agarre: disparador detras de la hoja (los botones, delante, ganan el rayo); cubre tapa, cantos y hojas vacias.
            var grab = new GameObject("Agarre");
            grab.transform.SetParent(half, false);
            grab.transform.localPosition = new Vector3(sign * (coverW + 0.01f) / 2f, 0f, (StackDepth + CoverThickness) / 2f + 0.0005f);
            var box = grab.AddComponent<BoxCollider>();
            box.size = new Vector3(coverW + 0.03f, coverH + 0.02f, StackDepth + CoverThickness);
            box.isTrigger = false; // solido: el libro se empuja y no se atraviesa. Sigue siendo el blanco del rayo de agarre.
            grabColliders.Add(box);
            grab.AddComponent<GrimoireGrab>().Configure(this, root, transform);
        }

        private void BuildSpine()
        {
            float h = PageHeight + 2f * CoverMargin;
            Transform spine = Primitive("Lomo", PrimitiveType.Cylinder, root, new Vector3(0f, 0f, StackDepth + CoverThickness * 0.6f),
                new Vector3(0.046f, h / 2f, 0.026f), buttonMaterial != null ? buttonMaterial : coverMaterial);
            spine.localRotation = Quaternion.identity;
            for (int k = -1; k <= 1; k++)
                Primitive("Nervio", PrimitiveType.Cylinder, root, new Vector3(0f, k * h * 0.3f, StackDepth + CoverThickness * 0.6f),
                    new Vector3(0.048f, 0.003f, 0.028f), goldMaterial);
            // Cabezadas: el canto de las hojas en el lomo, arriba y abajo.
            for (int k = -1; k <= 1; k += 2)
                Box("Cabezada", root, new Vector3(0f, k * (PageHeight / 2f + 0.002f), StackDepth * 0.5f), new Vector3(0.02f, 0.006f, StackDepth), ribbonMaterial);
        }

        /// <summary>Cinta marcapaginas que asoma por abajo del lomo, con cola en V y un sello de cera.</summary>
        private void BuildRibbon()
        {
            const float Width = 0.012f, Length = 0.085f;
            float top = -HalfH + 0.02f;
            float y = top - Length / 2f;
            Box("Cinta", root, new Vector3(0.009f, y, -0.0016f), new Vector3(Width, Length, 0.0012f), ribbonMaterial);
            float end = top - Length;
            Transform tailA = Box("ColaCinta", root, new Vector3(0.006f, end - 0.006f, -0.0016f), new Vector3(Width * 0.5f, 0.016f, 0.0012f), ribbonMaterial);
            tailA.localRotation = Quaternion.Euler(0f, 0f, -14f);
            Transform tailB = Box("ColaCinta", root, new Vector3(0.012f, end - 0.006f, -0.0016f), new Vector3(Width * 0.5f, 0.016f, 0.0012f), ribbonMaterial);
            tailB.localRotation = Quaternion.Euler(0f, 0f, 14f);
            Transform seal = Primitive("SelloCera", PrimitiveType.Cylinder, root, new Vector3(0.009f, top - Length * 0.62f, -0.0035f),
                new Vector3(0.03f, 0.0018f, 0.028f), waxMaterial);
            seal.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Transform stamp = Primitive("SelloCeraRelieve", PrimitiveType.Cylinder, root, new Vector3(0.009f, top - Length * 0.62f, -0.0052f),
                new Vector3(0.018f, 0.0009f, 0.018f), waxMaterial);
            stamp.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Tint(stamp, new Color(0.45f, 0.06f, 0.05f));
        }

        private static Transform Box(string name, Transform parent, Vector3 local, Vector3 size, Material material) =>
            Primitive(name, PrimitiveType.Cube, parent, local, size, material);

        private static Transform Primitive(string name, PrimitiveType type, Transform parent, Vector3 local, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material != null ? material : RuntimeMaterials.SharedLit; // sin material propio: el por defecto de CreatePrimitive sale magenta en Quest (KI-178)
            DestroyImmediate(go.GetComponent<Collider>());
            return go.transform;
        }

        private static Transform Quad(string name, Transform parent, Vector3 local, Vector2 size, Material material)
        {
            Transform t = Primitive(name, PrimitiveType.Quad, parent, local, new Vector3(size.x, size.y, 1f), material);
            t.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }

        /// <summary>Tono distinto sin otro material (solo al construir).</summary>
        private static void Tint(Transform t, Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            t.GetComponent<Renderer>().SetPropertyBlock(block);
        }
    }
}
