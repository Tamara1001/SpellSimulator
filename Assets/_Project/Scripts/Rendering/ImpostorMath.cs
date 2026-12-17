using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// impostores (KI-253): cuentas puras de los impostores de lo lejano (árboles y rocas; estructuras a pedido). Las comparten el horneador
    /// (Editor/Map/ImpostorBaker), el campo de runtime (<see cref="ImpostorField"/>) y el shader <c>SpellSimulator/Impostor</c>, que repite
    /// las mismas fórmulas en HLSL: si se cambia una, se cambia en los dos lados.
    /// <para><b>Vistas:</b> hemi-octaedro de <c>N × N</c> cuadros (solo la mitad de arriba: desde abajo no se mira nada). El borde de la
    /// grilla son las vistas horizontales (4·(N−1)); el centro, la de arriba. Cada cuadro es una foto ortográfica del objeto (material real,
    /// pase de tinta incluido) desde esa dirección; el impostor elige el cuadro más cercano a la dirección al ojo y pone un cuadro plano
    /// perpendicular a ESA dirección (no a la cámara): así la foto se ve sin deformarse.</para>
    /// <para><b>Distancias:</b> el real se dibuja hasta <see cref="SlotStart"/> (la del nivel de calidad o más, si el objeto es tan grande que
    /// su foto se vería borrosa) y el impostor aparece con tramado en los <see cref="FadeWidth"/> m de antes. El contorno de tinta real termina
    /// en el mismo lugar (<see cref="InkFade"/>).</para>
    /// </summary>
    public static class ImpostorMath
    {
        /// <summary>Cuadros por lado del hemi-octaedro (36 vistas: 20 horizontales, cada 18°).</summary>
        public const int DefaultFrames = 6;
        /// <summary>Píxeles por cuadro en el atlas (el horneado se hace al doble y se promedia).</summary>
        public const int DefaultCell = 160;
        /// <summary>Supermuestreo del horneado (lado).</summary>
        public const int Supersample = 2;
        /// <summary>Margen del cuadro alrededor de la esfera del objeto (la tinta sale un poco de la silueta).</summary>
        public const float Margin = 1.06f;
        /// <summary>Metros en los que el impostor aparece con tramado antes de que se apague el real.</summary>
        public const float FadeWidth = 4f;
        /// <summary>Histéresis (m) para volver a prender el real: no titila al quedarse justo en el borde.</summary>
        public const float Hysteresis = 1f;
        /// <summary>Tope de lugares en el atlas.</summary>
        public const int MaxSlots = 16;

        // ---------------------------------------------------------------- vistas

        /// <summary>Dirección (y ≥ 0; lo de abajo se aplasta al horizonte) → coordenada del hemi-octaedro en [0,1]².</summary>
        public static Vector2 HemiOctEncode(Vector3 d)
        {
            d.y = Mathf.Max(d.y, 0f);
            float s = Mathf.Abs(d.x) + d.y + Mathf.Abs(d.z);
            if (s < 1e-6f) return new Vector2(0.5f, 0.5f);
            d /= s;
            return new Vector2((d.x + d.z) * 0.5f + 0.5f, (d.x - d.z) * 0.5f + 0.5f);
        }

        /// <summary>Coordenada del hemi-octaedro en [0,1]² → dirección unitaria con y ≥ 0.</summary>
        public static Vector3 HemiOctDecode(Vector2 uv)
        {
            float px = uv.x * 2f - 1f, py = uv.y * 2f - 1f;
            float x = (px + py) * 0.5f, z = (px - py) * 0.5f;
            float y = 1f - Mathf.Abs(x) - Mathf.Abs(z);
            return new Vector3(x, Mathf.Max(y, 0f), z).normalized;
        }

        /// <summary>Cuadro (columna, fila) más cercano a la dirección <paramref name="d"/> (espacio del objeto).</summary>
        public static Vector2Int FrameOf(Vector3 d, int frames)
        {
            Vector2 uv = HemiOctEncode(d);
            int n = frames - 1;
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(uv.x * n), 0, n), Mathf.Clamp(Mathf.RoundToInt(uv.y * n), 0, n));
        }

        /// <summary>Dirección (del objeto hacia la cámara) del cuadro (columna, fila).</summary>
        public static Vector3 FrameDirection(int column, int row, int frames)
        {
            float n = frames - 1;
            return HemiOctDecode(new Vector2(column / n, row / n));
        }

        /// <summary>
        /// Ejes del cuadro que mira desde <paramref name="d"/>: los mismos que da <c>Quaternion.LookRotation(-d, arriba)</c> a la cámara
        /// del horneado (derecha y arriba de la foto). Arriba es +Y salvo en la vista cenital, donde es +Z.
        /// </summary>
        public static void FrameBasis(Vector3 d, out Vector3 right, out Vector3 up)
        {
            Vector3 hint = Mathf.Abs(d.y) > 0.999f ? Vector3.forward : Vector3.up;
            Vector3 f = -d;
            right = Vector3.Cross(hint, f).normalized;
            up = Vector3.Cross(f, right);
        }

        /// <summary>Gira <paramref name="v"/> por <paramref name="yaw"/> (radianes) alrededor de Y, como <c>Quaternion.Euler(0, yaw°, 0)</c>.</summary>
        public static Vector3 RotateY(Vector3 v, float yaw)
        {
            float s = Mathf.Sin(yaw), c = Mathf.Cos(yaw);
            return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
        }

        /// <summary>Lo inverso de <see cref="RotateY"/>: del mundo al objeto.</summary>
        public static Vector3 UnrotateY(Vector3 v, float yaw) => RotateY(v, -yaw);

        /// <summary>Giro (radianes) alrededor de Y de una rotación: el de su adelante proyectado al piso (las rocas tienen ±8° de vuelco, que se ignoran).</summary>
        public static float YawOf(Quaternion q)
        {
            Vector3 f = q * Vector3.forward;
            if (f.x * f.x + f.z * f.z < 1e-8f) f = q * Vector3.up;   // de punta: vale cualquier cosa estable
            return Mathf.Atan2(f.x, f.z);
        }

        // ---------------------------------------------------------------- atlas

        /// <summary>Lugares por fila para <paramref name="slots"/> lugares (cuadrado).</summary>
        public static int SlotsPerRow(int slots) => Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(Mathf.Max(1, slots))));

        /// <summary>Lado del atlas en píxeles.</summary>
        public static int AtlasSize(int slots, int frames, int cell) => SlotsPerRow(slots) * frames * cell;

        /// <summary>Píxel de abajo a la izquierda del cuadro (columna, fila) del lugar <paramref name="slot"/>.</summary>
        public static Vector2Int FrameOrigin(int slot, int column, int row, int slotsPerRow, int frames, int cell)
        {
            int sx = slot % slotsPerRow, sy = slot / slotsPerRow;
            return new Vector2Int((sx * frames + column) * cell, (sy * frames + row) * cell);
        }

        /// <summary>UV en el atlas de la esquina (<paramref name="cx"/>, <paramref name="cy"/> en −1..1) del cuadro (columna, fila) del lugar.</summary>
        public static Vector2 AtlasUv(int slot, int column, int row, float cx, float cy, int slotsPerRow, int frames)
        {
            float total = slotsPerRow * frames;
            int sx = slot % slotsPerRow, sy = slot / slotsPerRow;
            return new Vector2((sx * frames + column + cx * 0.5f + 0.5f) / total, (sy * frames + row + cy * 0.5f + 0.5f) / total);
        }

        /// <summary>Bytes de un atlas cuadrado comprimido en ASTC <paramref name="block"/>×<paramref name="block"/> (16 B por bloque), con mipmaps (×4/3).</summary>
        public static long AstcBytes(int size, int block, bool mips)
        {
            long blocks = (long)((size + block - 1) / block) * ((size + block - 1) / block);
            long b = blocks * 16;
            return mips ? b * 4 / 3 : b;
        }

        // ---------------------------------------------------------------- distancias por calidad

        private static readonly float[] VrStart = { 22f, 30f, 40f };          // Baja, Media, Alta (Quest)
        private static readonly float[] PcStart = { 40f, 55f, 70f, 90f };     // Baja, Media, Alta, Ultra
        private static readonly float[] WebStart = { 32f, 42f, 55f };

        /// <summary>
        /// Distancia (m) donde arrancan los impostores con el preset <paramref name="preset"/> de la plataforma; 0 = apagados (todo real).
        /// En el visor es lo que más pesa (el shader por píxel, KI-253): se adelanta en Baja.
        /// </summary>
        public static float StartDistance(GraphicsPlatform platform, int preset)
        {
            float[] t = platform == GraphicsPlatform.Vr ? VrStart : platform == GraphicsPlatform.WebGL ? WebStart : PcStart;
            return t[Mathf.Clamp(preset, 0, t.Length - 1)];
        }

        /// <summary>
        /// Metros por cada metro de radio del objeto a partir de los que su foto ya no se ve borrosa (aumento ≤ ~2× con 160 px por cuadro):
        /// un árbol de 5 m de radio no pasa a impostor antes de 30 m en el visor; una estructura de 15 m, antes de 90.
        /// Sale de distancia ≥ radio · alto de pantalla / (celda · tan(fov/2) · 2).
        /// </summary>
        public static float RadiusFactor(GraphicsPlatform platform) => platform == GraphicsPlatform.Pc ? 7.5f : 6f;

        /// <summary>Distancia de cambio de un objeto de radio <paramref name="radius"/> (m); infinito si los impostores están apagados.</summary>
        public static float SlotStart(float start, float radius, float radiusFactor) =>
            start <= 0f ? float.PositiveInfinity : Mathf.Max(start, radius * radiusFactor);

        /// <summary>
        /// ¿Se apaga el objeto real a <paramref name="distance"/>? Con histéresis: si ya estaba apagado, sigue así hasta acercarse
        /// <see cref="Hysteresis"/> m más.
        /// </summary>
        public static bool HideReal(float distance, float slotStart, bool hiddenNow) =>
            hiddenNow ? distance > slotStart - Hysteresis : distance > slotStart;

        /// <summary>Opacidad del impostor (0..1) a <paramref name="distance"/>: tramado en los <see cref="FadeWidth"/> m antes del cambio.</summary>
        public static float ImpostorFade(float distance, float slotStart) =>
            float.IsInfinity(slotStart) ? 0f : Mathf.Clamp01((distance - (slotStart - FadeWidth)) / FadeWidth);

        /// <summary>
        /// Comienzo y fin (m) del desvanecido del contorno de tinta real (global <c>_InkFadeOverride</c> de StylizedLit): termina donde
        /// arrancan los impostores, que traen la tinta en la foto. (0, 0) = el de cada material (12–40 m), si los impostores están apagados.
        /// </summary>
        public static Vector2 InkFade(float start) => start <= 0f ? Vector2.zero : new Vector2(start * 0.7f, start);

        // ---------------------------------------------------------------- tinta horneada

        /// <summary>Alto de pantalla de referencia (px por ojo del Quest 3 con la escala de render media) y tan(fov vertical / 2).</summary>
        public const float RefScreenHeight = 1800f, RefTanHalfFov = 1.1f;
        /// <summary>Ancho buscado de la tinta del impostor en pantalla, en px, justo donde aparece (la real ya está desvanecida ahí).</summary>
        public const float TargetInkPx = 1.2f;

        /// <summary>
        /// Ancho de la tinta en texeles del atlas para un objeto de radio <paramref name="radius"/>, para que donde aparece
        /// (<paramref name="slotStart"/> m) mida ~<see cref="TargetInkPx"/> px. Entre 1 y 3 texeles: más fina se pierde, más gruesa empasta.
        /// </summary>
        public static float InkTexels(float radius, float slotStart, int cell)
        {
            float texel = 2f * radius * Margin / cell;
            float pixel = 2f * slotStart * RefTanHalfFov / RefScreenHeight;
            if (texel <= 0f) return 1f;
            return Mathf.Clamp(TargetInkPx * pixel / texel, 1f, 3f);
        }

        /// <summary>
        /// Valor de <c>_OutlineWidth</c> («px a 1080p») que da <paramref name="texels"/> texeles finales en un horneado de
        /// <paramref name="renderHeight"/> px de alto con supermuestreo <paramref name="supersample"/>.
        /// </summary>
        public static float OutlineWidthParam(float texels, int renderHeight, int supersample) =>
            texels * supersample * 1080f / Mathf.Max(1, renderHeight);

        // ---------------------------------------------------------------- firmas

        /// <summary>
        /// Nombre de material sin el número de tinte del final (<c>StylizedFoliage_TreePine_2</c> → <c>StylizedFoliage_TreePine</c>): los
        /// árboles que solo cambian de tinte comparten foto y el tinte va por vértice (<see cref="TintRatio"/>).
        /// </summary>
        public static string BaseMaterialName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            int i = name.Length;
            while (i > 0 && char.IsDigit(name[i - 1])) i--;
            if (i < name.Length && i > 0 && name[i - 1] == '_') return name.Substring(0, i - 1);
            return name;
        }

        /// <summary>Tinte por vértice del impostor: color de este árbol / color con el que se horneó, por canal, entre 0,25 y 2 (se guarda a la mitad).</summary>
        public static Color TintRatio(Color instance, Color baked)
        {
            float R(float a, float b) => b > 1e-4f ? Mathf.Clamp(a / b, 0.25f, 2f) : 1f;
            return new Color(R(instance.r, baked.r), R(instance.g, baked.g), R(instance.b, baked.b), 1f);
        }

        /// <summary>Lado (m) de las celdas en que se agrupan los impostores (una malla y un dibujo por celda; la cámara descarta las de atrás).</summary>
        public const float SectorSize = 40f;

        /// <summary>Celda de un punto (x, z).</summary>
        public static Vector2Int Sector(float x, float z) =>
            new Vector2Int(Mathf.FloorToInt(x / SectorSize), Mathf.FloorToInt(z / SectorSize));
    }
}
