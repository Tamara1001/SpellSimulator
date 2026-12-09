using System;
using System.Collections.Generic;
using System.Text;

namespace SpellSimulator.Player
{
    /// <summary>Con qué se juega, para contar por separado lo aprendido (en PC, con mandos o con las manos rastreadas).</summary>
    public enum HintDevice { Pc = 0, Controllers = 1, Hands = 2 }

    /// <summary>Lo que hay en juego ahora, para elegir qué renglones de la chuleta sirven (Docs/CONTROLES_ARRANQUE_PLAN.md).</summary>
    public struct SheetContext
    {
        /// <summary>La mano principal es la derecha.</summary>
        public bool MainRight;
        /// <summary>Lleva en la mano principal algo que dibuja o borra (pluma, goma).</summary>
        public bool HasTool;
        /// <summary>Lo de la mano principal tiene tamaños (goma).</summary>
        public bool HasWidth;
        /// <summary>Hay algo en la mano o equipado en el cinturón.</summary>
        public bool CanSwitchOrThrow;
        /// <summary>La pluma está sin tinta.</summary>
        public bool InkEmpty;
        /// <summary>Ya dibujó al menos una vez (deshacer tiene sentido).</summary>
        public bool DrewOnce;
    }

    /// <summary>Un renglón de la chuleta: la acción que lo apaga al aprenderse y su texto TMP («[ícono] Dibujar»).</summary>
    public struct SheetRow
    {
        public PlayerAction Action;
        public string Text;
    }

    /// <summary>
    /// Reglas puras de la chuleta de controles que se va borrando (sin MonoBehaviour; test en Tests/EditMode/ControlHintMathTests):
    /// cuántos usos apagan un renglón, cómo se guardan los contadores, qué renglones van en cada mano según lo que hay en juego y
    /// qué pistas de PC se apagan. Los textos son constantes: armar la lista no aloca strings.
    /// </summary>
    public static class ControlHintMath
    {
        /// <summary>Usos con éxito que apagan un renglón (decisión del 2026-12-07).</summary>
        public const int LearnUses = 2;
        /// <summary>Renglones como máximo por mano (la chuleta es chica).</summary>
        public const int MaxRows = 4;

        // Textos de los renglones (mandos). Íconos del sprite asset Resources/UI/InfoIcons.
        public const string RowUndo = "<sprite name=\"vr_x\"> Deshacer el último trazo";
        public const string RowGrimoire = "<sprite name=\"vr_y\"> Grimorio · mantener: reiniciar";
        public const string RowSwitch = "<sprite name=\"vr_b\"> Mantener: dejar flotando";
        public const string RowJump = "<sprite name=\"vr_stick_updown\"> Arriba: saltar";
        public const string RowDraw = "<sprite name=\"vr_trigger\"> Dibujar";
        public const string RowGrab = "<sprite name=\"vr_grip\"> Agarrar";
        public const string RowReload = "<sprite name=\"vr_a\"> Recargar · mantener: cambiar tinta";

        // Modo manos. ui25-textos (B7, Tamara): un solo juego de gestos, el de Docs/GAME_DESIGN.md, igual en la chuleta, el grimorio y el
        // cartel de controles: girar la muñeca como para mirar la hora abre el reloj de esa mano (izq. herramientas y tintas; der.
        // botones). Los toques en muñeca y dorso (manos4) siguen andando, pero ya no se enseñan.
        public const string HandRowUndo = "<sprite name=\"hand_touch\"> Reloj de esta mano: Deshacer";
        public const string HandRowGrimoire = "<sprite name=\"hand_palm\"> Juntá y separá las palmas: grimorio";
        public const string HandRowSwitch = "<sprite name=\"hand_touch\"> Reloj de esta mano: tocá otra herramienta";
        public const string HandRowReload = "<sprite name=\"hand_touch\"> Reloj de esta mano: Recargar";

        /// <summary>Clave del contador de una acción en un dispositivo («1.Undo»).</summary>
        public static string Key(HintDevice device, PlayerAction action) => ((int)device).ToString() + "." + action.ToString();

        /// <summary>True si con esa cantidad de usos el renglón ya se apagó.</summary>
        public static bool IsLearned(int uses) => uses >= LearnUses;

        /// <summary>Contadores a texto para PlayerPrefs: «1.Undo=2;0.Draw=1». Orden estable (por clave).</summary>
        public static string Serialize(Dictionary<string, int> counts)
        {
            var keys = new List<string>(counts.Keys);
            keys.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder(keys.Count * 12);
            foreach (string k in keys)
            {
                if (counts[k] <= 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(k).Append('=').Append(counts[k]);
            }
            return sb.ToString();
        }

        /// <summary>Lee lo guardado por <see cref="Serialize"/>; ignora lo roto. Limpia <paramref name="into"/> antes.</summary>
        public static void Parse(string text, Dictionary<string, int> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(text)) return;
            foreach (string part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                if (int.TryParse(part.Substring(eq + 1), out int n) && n > 0) into[part.Substring(0, eq)] = n;
            }
        }

        /// <summary>
        /// Renglones pendientes de una mano (mandos), en orden de importancia, hasta <see cref="MaxRows"/>. Los botones fijos de cada
        /// mando (X/Y izquierda; A, B y el stick derecha) van en su mano; gatillo y agarre, en la principal.
        /// </summary>
        public static void BuildRows(bool rightHand, SheetContext ctx, Func<PlayerAction, bool> learned, List<SheetRow> into)
        {
            into.Clear();
            bool main = rightHand == ctx.MainRight;
            if (rightHand && ctx.InkEmpty) Add(into, learned, PlayerAction.Reload, RowReload);
            if (main && ctx.HasTool) Add(into, learned, PlayerAction.Draw, RowDraw);
            // Con herramienta en la mano principal su gatillo no agarra otra cosa (la sostiene o dibuja): sin «Agarrar» (tooltips18).
            if (main && !ctx.HasTool) Add(into, learned, PlayerAction.Grab, RowGrab);
            if (!rightHand && ctx.HasTool && ctx.DrewOnce) Add(into, learned, PlayerAction.Undo, RowUndo);
            if (!rightHand) Add(into, learned, PlayerAction.Grimoire, RowGrimoire);
            if (rightHand && ctx.CanSwitchOrThrow) Add(into, learned, PlayerAction.NextSlot, RowSwitch);
            if (rightHand) Add(into, learned, PlayerAction.Jump, RowJump);
        }

        /// <summary>
        /// Renglones pendientes de una mano con las manos rastreadas (ui25-textos): el reloj derecho (girar la muñeca como para mirar la
        /// hora) tiene Recargar y Deshacer; el izquierdo, las herramientas; juntar y separar las palmas abre el grimorio. Cada renglón va
        /// en la mano de su reloj.
        /// </summary>
        public static void BuildHandRows(bool rightHand, SheetContext ctx, Func<PlayerAction, bool> learned, List<SheetRow> into)
        {
            into.Clear();
            if (rightHand && ctx.InkEmpty) Add(into, learned, PlayerAction.Reload, HandRowReload);
            if (rightHand && ctx.HasTool && ctx.DrewOnce) Add(into, learned, PlayerAction.Undo, HandRowUndo);
            if (!rightHand && ctx.CanSwitchOrThrow) Add(into, learned, PlayerAction.NextSlot, HandRowSwitch);
            if (!rightHand) Add(into, learned, PlayerAction.Grimoire, HandRowGrimoire);
        }

        private static void Add(List<SheetRow> into, Func<PlayerAction, bool> learned, PlayerAction action, string text)
        {
            if (into.Count >= MaxRows || learned(action)) return;
            into.Add(new SheetRow { Action = action, Text = text });
        }

        /// <summary>
        /// Acción que apaga una pista de PC, o null si esa tecla se queda siempre. Se apagan las obvias y frecuentes (Clic, Clic der.,
        /// Rueda); R, V, Q, Tab y las de la mira se quedan (Docs/CONTROLES_ARRANQUE_PLAN.md, decisión 3).
        /// </summary>
        public static PlayerAction? PcFadingAction(string key)
        {
            switch (key)
            {
                case "Clic": return PlayerAction.Draw;
                case "Clic der.": return PlayerAction.Undo;
                case "Ctrl+Z": return PlayerAction.Undo;
                case "Rueda": return PlayerAction.Width;
                // Primeras veces (tooltips-primeras18): también recargar, arrojar y cambiar tinta. Tab y las de la mira, por su lado.
                case "R": return PlayerAction.Reload;
                case "Q": return PlayerAction.Throw;
                case "V": return PlayerAction.InkCycle;
                default: return null;
            }
        }

        /// <summary>
        /// Saca de una pista de PC («Clic: dibujar | R: tinta») las partes ya aprendidas. Si no saca nada devuelve la misma cadena
        /// (sin alocar); si saca, arma una nueva (se llama solo al cambiar el inventario o lo aprendido, nunca por frame).
        /// </summary>
        public static string FilterPcHints(string hints, Func<PlayerAction, bool> learned)
        {
            if (string.IsNullOrEmpty(hints)) return hints;
            string[] parts = hints.Split('|');
            bool drop = false;
            foreach (string p in parts)
                if (Fades(p, learned)) { drop = true; break; }
            if (!drop) return hints;
            var sb = new StringBuilder(hints.Length);
            foreach (string p in parts)
            {
                if (Fades(p, learned)) continue;
                string t = p.Trim();
                if (t.Length == 0) continue;
                if (sb.Length > 0) sb.Append(" | ");
                sb.Append(t);
            }
            return sb.ToString();
        }

        private static bool Fades(string part, Func<PlayerAction, bool> learned)
        {
            int colon = part.IndexOf(':');
            if (colon <= 0) return false;
            PlayerAction? a = PcFadingAction(part.Substring(0, colon).Trim());
            return a.HasValue && learned(a.Value);
        }
    }
}
