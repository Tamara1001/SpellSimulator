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
    /// <summary>Grimorio (ver Grimoire.cs): parte «Pages».</summary>
    public partial class Grimoire
    {
        /// <summary>Fila de opcion en la pagina derecha: nombre, boton -, valor, boton +.</summary>
        private void Stepper(float y, string name, string value, Action<int> change)
        {
            RowLabel(y, name);
            Place(Right, 0.018f, y, 0.026f, 0.026f, "-", ButtonSize * 1.1f, () => { change(-1); Refresh(); });
            Label(Right, 0.058f, y, 0.052f, 0.026f, value, ButtonSize, TextAlignmentOptions.Center);
            Place(Right, 0.098f, y, 0.026f, 0.026f, "+", ButtonSize * 1.1f, () => { change(1); Refresh(); });
        }

        private void RowLabel(float y, string name) =>
            Label(Right, -0.06f, y, 0.1f, 0.026f, name, ButtonSize, TextAlignmentOptions.Left);

        private void Note(int side, float y, string text) =>
            Label(side, 0f, y, ContentWidth, 0.018f, $"<i><color={GrimoireTexts.Faded}>{text}</color></i>", SmallSize, TextAlignmentOptions.Center);

        /// <summary>Vuelve a dibujar la pantalla actual sin sonido de pagina (tras cambiar una opcion).</summary>
        private void Refresh() => Show(screen, glyph);

        /// <summary>Separación entre botones de una fila y ancho máximo de un botón de la barra de abajo (ui25).</summary>
        private const float RowGap = 0.008f, BarButtonMaxWidth = 0.094f;

        /// <summary>Botones extra de la barra de abajo de la página izquierda, que cada pantalla pide antes de <see cref="PlaceMenuButton"/>.</summary>
        private readonly List<(string label, Action action)> leftBar = new List<(string, Action)>();

        /// <summary>Pide un botón en la barra de abajo de la página izquierda (queda a la derecha de «Índice», sin pisarse).</summary>
        private void AddLeftBar(string label, Action action) => leftBar.Add((label, action));

        /// <summary>
        /// Barra de abajo de la página izquierda: «Índice» (vuelve al índice del grimorio; antes «Menú», que en la muñeca es la pausa)
        /// y lo que pidió la pantalla, repartidos con <see cref="GrimoireLayout.RowButtonX"/> (ui25: antes «Probar» quedaba encima).
        /// </summary>
        private void PlaceMenuButton()
        {
            leftBar.Insert(0, ("Índice", () => Go(GrimoireScreen.Menu)));
            ButtonRow(Left, BarY, ContentWidth, BarButtonMaxWidth, ButtonSize * 0.9f, leftBar);
            leftBar.Clear();
        }

        /// <summary>Fila de botones iguales centrada en la página, sin superponerse ni salir de <paramref name="width"/>.</summary>
        private void ButtonRow(int side, float y, float width, float maxWidth, float fontSize, IReadOnlyList<(string label, Action action)> items)
        {
            int n = items.Count;
            float w = GrimoireLayout.RowButtonWidth(n, width, RowGap, maxWidth);
            for (int i = 0; i < n; i++)
                Place(side, GrimoireLayout.RowButtonX(i, n, w, RowGap, 0f), y, w, BarHeight, items[i].label, fontSize, items[i].action);
        }

        /// <summary>Paginacion abajo de la pagina derecha: anterior, "i de n" y siguiente.</summary>
        private void Pager(int index, int count, Action previous, Action next)
        {
            if (count <= 1 || index < 0) return;
            if (index > 0) Place(Right, -0.066f, BarY, 0.094f, BarHeight, "« Anterior", ButtonSize * 0.85f, previous);
            Label(Right, 0f, BarY, 0.036f, BarHeight, $"<color={GrimoireTexts.Faded}>{index + 1} / {count}</color>", SmallSize, TextAlignmentOptions.Center);
            if (index < count - 1) Place(Right, 0.066f, BarY, 0.094f, BarHeight, "Siguiente »", ButtonSize * 0.85f, next);
        }

        private string FirstSigil()
        {
            for (int k = 0; k < glyphs.Count; k++)
                if (dictionary.Dictionary.Get(glyphs[k]).Kind == GlyphKind.Sigil) return glyphs[k];
            return null;
        }

        private static int CountLore(GlyphLore lore)
        {
            int n = 0;
            foreach (var _ in lore.Ids) n++;
            return n;
        }

        // ---------------------------------------------------------------- textos y adornos

        private void SetTitle(int side, string text)
        {
            titles[side].text = GrimoireTexts.Title(text);
            if (!string.IsNullOrEmpty(text)) PlaceOrnament(side, 0f, OrnamentY, 0.15f);
        }

        private void SetBody(int side, string text, float top, float bottom, float size = BodySize)
        {
            TextMeshPro t = bodies[side];
            t.rectTransform.localPosition = new Vector3(0f, (top + bottom) / 2f, -0.0012f);
            t.rectTransform.sizeDelta = new Vector2(ContentWidth, top - bottom);
            t.fontSizeMax = size;
            t.fontSizeMin = size * 0.5f;
            t.lineSpacing = 4f;
            t.text = text;
        }

        /// <summary>Texto suelto del pool (filas de opciones, numeros de pagina, leyendas).</summary>
        private void Label(int side, float x, float y, float w, float h, string text, float size, TextAlignmentOptions alignment)
        {
            if (labelsUsed >= LabelPool) return;
            TextMeshPro t = labels[labelsUsed++];
            t.transform.SetParent(pages[side], false);
            t.rectTransform.localPosition = new Vector3(x, y, -0.0012f);
            t.rectTransform.sizeDelta = new Vector2(w, h);
            t.alignment = alignment;
            t.fontSizeMax = size;
            t.fontSizeMin = size * 0.6f;
            t.text = text;
            t.gameObject.SetActive(true);
        }

        private void PlaceOrnament(int side, float x, float y, float width)
        {
            if (ornamentsUsed >= OrnamentPool) return;
            Transform o = ornaments[ornamentsUsed++];
            o.SetParent(pages[side], false);
            o.localPosition = new Vector3(x, y, -0.0008f);
            o.localScale = new Vector3(width, width * 0.125f, 1f);
            o.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- trazo animado (pagina izquierda)

        /// <summary>Plantilla en [0,1] (Y arriba) centrada en center (UV de la pagina) con un lado de size metros.</summary>
        private void QueueTemplate(List<List<Vector2>> strokes, Vector2 center, float size)
        {
            float sx = size / PageWidth, sy = size / PageHeight;
            foreach (var stroke in strokes)
            {
                // Suaviza la escalera de la plantilla y remuestrea por longitud de arco (en metros): misma densidad
                // de puntos en todos los glifos, asi la velocidad es pareja.
                GrimoireStrokeMath.Smooth(stroke, GrimoireStrokeMath.SmoothRadiusFor(stroke.Count), tmpSmooth);
                tmpPath.Clear();
                for (int i = 0; i < tmpSmooth.Count; i++) tmpPath.Add(tmpSmooth[i] * size);
                tmpResampled.Clear();
                GrimoireStrokeMath.Resample(tmpPath, GrimoireStrokeMath.StepMeters, tmpResampled);
                for (int i = 0; i < tmpResampled.Count; i++)
                {
                    Vector2 p = tmpResampled[i] / size;
                    strokeQueue.Add((new Vector2(center.x + (p.x - 0.5f) * sx, center.y + (p.y - 0.5f) * sy), i == 0, SigilLineWidth));
                }
            }
        }

        /// <summary>Ancho de la linea de los sigilos del libro (m): fina y limpia.</summary>
        private const float SigilLineWidth = 0.0035f;
        /// <summary>Lado (px) de la textura de la pagina izquierda.</summary>
        private const int PageTextureSize = 1024;

        private void QueueRing(Vector2 center, float radius, float width)
        {
            int Segments = Mathf.Max(16, Mathf.CeilToInt(2f * Mathf.PI * radius / GrimoireStrokeMath.StepMeters));
            for (int i = 0; i <= Segments; i++)
            {
                float a = i / (float)Segments * Mathf.PI * 2f + Mathf.PI * 0.5f;
                strokeQueue.Add((new Vector2(center.x + Mathf.Cos(a) * radius / PageWidth, center.y + Mathf.Sin(a) * radius / PageHeight), i == 0, width));
            }
        }

        private void AnimateStroke()
        {
            if (strokeIndex >= strokeQueue.Count) return;
            // Velocidad fija de la pluma (KI-209): los puntos estan equiespaciados, asi que puntos por segundo = metros por segundo.
            if (strokeRate <= 0f) strokeRate = GrimoireStrokeMath.PointsPerSecond;
            strokeBudget += strokeRate * Time.deltaTime;
            while (strokeBudget >= 1f && strokeIndex < strokeQueue.Count)
            {
                var (uv, start, width) = strokeQueue[strokeIndex++];
                leftCanvas.DrawAt(uv, start, width);
                strokeBudget -= 1f;
            }
        }

        // ---------------------------------------------------------------- pools

        private void HidePools()
        {
            SetHover(null);
            for (int i = 0; i < buttons.Length; i++) buttons[i].gameObject.SetActive(false);
            for (int i = 0; i < LabelPool; i++) labels[i].gameObject.SetActive(false);
            for (int i = 0; i < OrnamentPool; i++) ornaments[i].gameObject.SetActive(false);
            buttonsUsed = labelsUsed = ornamentsUsed = 0;
        }

        /// <summary>
        /// Toma el siguiente boton libre del pool, lo pone en la pagina (coordenadas locales de la pagina), lo rotula
        /// y le asigna la accion. Solo se llama al cambiar de pantalla, no por frame.
        /// </summary>
        private GrimoireButton Place(int side, float x, float y, float w, float h, string label, float fontSize, Action action)
        {
            if (buttonsUsed >= buttons.Length) return null;
            GrimoireButton b = buttons[buttonsUsed++];
            b.transform.SetParent(pages[side], false);
            b.transform.localPosition = new Vector3(x, y, -0.0004f);
            b.transform.localRotation = Quaternion.identity;
            b.Layout(w, h, label, fontSize, action);
            b.gameObject.SetActive(true);
            return b;
        }
    }
}
