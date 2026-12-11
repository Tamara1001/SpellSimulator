using System.Collections.Generic;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>Flecha grande al lado del ícono (solo con mandos: el stick derecho arriba o abajo).</summary>
    public enum SignArrow { None = 0, Up = 1, Down = 2 }

    /// <summary>Íconos de un cartel (nombres de sprite de Resources/UI/InfoIcons) para cada dispositivo.</summary>
    public readonly struct SignIconSet
    {
        public readonly string Pc, Controllers, Hands;
        public readonly SignArrow Arrow;
        /// <summary>El ícono es lo principal del cartel (saltar y agacharse en la terraza): ocupa todo el alto.</summary>
        public readonly bool Big;

        public SignIconSet(string pc, string controllers, string hands, SignArrow arrow = SignArrow.None, bool big = false)
        {
            Pc = pc; Controllers = controllers; Hands = hands; Arrow = arrow; Big = big;
        }

        /// <summary>Un solo ícono para todos los dispositivos (objetos, destinos y glifos).</summary>
        public SignIconSet(string all) : this(all, all, all) { }

        public string For(HintDevice device) => device == HintDevice.Hands ? Hands : device == HintDevice.Controllers ? Controllers : Pc;
    }

    /// <summary>
    /// iconos23 (Tamara): qué ícono lleva cada cartel del mundo, por su nombre de GameObject. Lo consultan los constructores del mapa
    /// (MapTutorial.Note, CanvasDesigns.Sign y, desde textos24, las notas de las tiendas y la campana) al armar el cartel y <see cref="SignIcon"/> en el juego para cambiarlo según el dispositivo.
    /// Primero los nombres exactos; después los prefijos (terminados en «*»). Sin entrada: el cartel queda sin ícono.
    /// Si cambian los controles: Docs/GAME_DESIGN.md, VrTutorialTexts y esta tabla.
    /// </summary>
    public static class SignIconMath
    {
        private static readonly KeyValuePair<string, SignIconSet>[] table =
        {
            // Terraza (nivel 1)
            Pair("Note_Tutorial_Jump", new SignIconSet("key_space", "vr_stick_updown", "hand_jump", SignArrow.Up, true)),
            Pair("Note_Tutorial_Crouch", new SignIconSet("key_c", "vr_stick_updown", "hand_crouch", SignArrow.Down, true)),
            Pair("Note_Tutorial_Move", new SignIconSet("keys_wasd", "vr_stick_move", "hand_teleport")),
            Pair("Note_Tutorial_Skip", new SignIconSet("obj_lever")),
            Pair("Note_Tutorial_Skip_*", new SignIconSet("obj_lever")),
            Pair("Note_Tutorial_Restart", new SignIconSet("obj_lever")),   // mapa28: «Volver al tutorial», afuera de la puerta de la torre
            // Piso 2: agarrar
            Pair("Note_Tutorial_Practice", new SignIconSet("key_e", "vr_grip", "hand_fist")),
            Pair("Note_Tutorial_Grab", new SignIconSet("key_e", "vr_grip", "hand_fist")),
            Pair("Note_Tutorial_Pin", new SignIconSet("key_e", "vr_b", "hand_fist")),
            Pair("Note_Tutorial_Upright", new SignIconSet("mouse_wheel", "vr_stick_updown", "hand_pinch_move")),
            Pair("Note_Tutorial_Target", new SignIconSet("obj_target")),
            Pair("Note_Tutorial_Pile", new SignIconSet("obj_box")),
            // Piso 1: dibujo
            Pair("Note_Tutorial_Refill", new SignIconSet("obj_inkwell")),
            Pair("Note_Tutorial_Ink", new SignIconSet("obj_inkwell")),
            Pair("Note_Tutorial_Book", new SignIconSet("obj_book")),
            Pair("Note_Tutorial_TraceEarth", new SignIconSet("glyph_earth")),
            Pair("Note_Tutorial_TraceColumn", new SignIconSet("glyph_column")),
            Pair("Note_Tutorial_TraceRing", new SignIconSet("glyph_magic_circle")),
            Pair("Note_Tutorial_Erase", new SignIconSet("obj_eraser")),
            Pair("Note_Tutorial_Cloth", new SignIconSet("obj_cloth")),
            Pair("Note_Tutorial_Final", new SignIconSet("obj_easel")),
            Pair("Note_Tutorial_Door", new SignIconSet("obj_door")),
            Pair("Note_Tutorial_Stone", new SignIconSet("obj_rock")),   // torre24: «Tirá la piedra» arriba de la puerta de madera del piso 1
            // Carteles de madera de afuera (CanvasDesigns.Sign)
            Pair("Sign_Archive_0", new SignIconSet("dest_archive")),
            Pair("Sign_Archive_*", new SignIconSet("obj_book")),
            Pair("Sign_Lab", new SignIconSet("dest_lab")),
            Pair("Sign_WaterLab_*", new SignIconSet("glyph_water")),
            Pair("Sign_WindField_*", new SignIconSet("glyph_wind_directs_air")),
            Pair("Sign_WindGarden", new SignIconSet("glyph_wind_directs_air")),
            Pair("Sign_FireField_*", new SignIconSet("glyph_fire")),
            Pair("Sign_EarthShop_*", new SignIconSet("glyph_earth")),
            Pair("Sign_Bowling", new SignIconSet("obj_rock")),
            Pair("Sign_RuneLesson", new SignIconSet("obj_stamp")),
            Pair("Sign_Struct_Watchtower", new SignIconSet("dest_tower")),
            Pair("Sign_Struct_Cave", new SignIconSet("dest_portal")),
            Pair("Sign_Struct_StoneCircle", new SignIconSet("dest_portal")),
            Pair("Sign_Struct_Shrine", new SignIconSet("obj_stamp")),
            Pair("Sign_Struct_SupplyStall", new SignIconSet("dest_shops")),
            // textos24 (auditoría estandares24): cabañas, palanca de daño del laboratorio y cartelito de la campana.
            Pair("Sign_Struct_Cabin_*", new SignIconSet("obj_inkwell")),
            Pair("Sign_NoDamage", new SignIconSet("obj_lever")),
            Pair("Toy_BellSign", new SignIconSet("glyph_wind_directs_air", "hand_palm", "hand_palm")),
            // textos24: notas del fondo de las tiendas del Archivo (MapRestocker.Note).
            Pair("Shop_Note_Pens", new SignIconSet("obj_quill")),
            Pair("Shop_Note_Canvas", new SignIconSet("obj_sheet")),
            Pair("Shop_Note_Ink", new SignIconSet("obj_bottle")),
            Pair("Shop_Note_Stamps", new SignIconSet("obj_stamp")),
            Pair("Shop_Note_Runes", new SignIconSet("obj_rock")),
            Pair("Sign_Lake*", new SignIconSet("obj_easel")),
            Pair("Sign_Path*", new SignIconSet("obj_easel")),
        };

        private static KeyValuePair<string, SignIconSet> Pair(string name, SignIconSet set) => new KeyValuePair<string, SignIconSet>(name, set);

        /// <summary>Todas las entradas (para los tests: cada ícono tiene que existir en el atlas).</summary>
        public static IReadOnlyList<KeyValuePair<string, SignIconSet>> Entries => table;

        /// <summary>Íconos del cartel con ese nombre. Se llama al armar el mapa y una vez al despertar el cartel, no por frame.</summary>
        public static bool TryGet(string signName, out SignIconSet set)
        {
            set = default;
            if (string.IsNullOrEmpty(signName)) return false;
            for (int i = 0; i < table.Length; i++)
                if (!IsPrefix(table[i].Key) && table[i].Key == signName) { set = table[i].Value; return true; }
            for (int i = 0; i < table.Length; i++)
            {
                string key = table[i].Key;
                if (IsPrefix(key) && signName.StartsWith(key.Substring(0, key.Length - 1), System.StringComparison.Ordinal)) { set = table[i].Value; return true; }
            }
            return false;
        }

        private static bool IsPrefix(string key) => key.EndsWith("*", System.StringComparison.Ordinal);

        /// <summary>Texto TMP del ícono (con el sprite asset InfoIcons puesto en el label).</summary>
        public static string Tag(string sprite) => string.IsNullOrEmpty(sprite) ? "" : "<sprite name=\"" + sprite + "\">";

        /// <summary>
        /// Tamaño (m) del ícono en un tablero de <paramref name="width"/> x <paramref name="height"/>: los grandes ocupan casi todo el alto;
        /// los demás, hasta 0,32 m, para que el texto siga entrando.
        /// </summary>
        public static float IconSize(float width, float height, bool big)
        {
            float max = big ? height - 0.05f : System.Math.Min(height - 0.08f, 0.32f);
            return System.Math.Max(0f, System.Math.Min(max, width * 0.4f));
        }
    }
}
