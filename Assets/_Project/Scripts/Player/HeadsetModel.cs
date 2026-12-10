namespace SpellSimulator.Player
{
    /// <summary>Visores de Meta que el juego distingue (quest2_27).</summary>
    public enum HeadsetKind
    {
        /// <summary>No se pudo saber (PC, navegador, otro visor o un nombre nuevo): se usan los valores de siempre.</summary>
        Unknown = 0,
        Quest1 = 1,
        Quest2 = 2,
        QuestPro = 3,
        Quest3 = 4,
        Quest3S = 5,
    }

    /// <summary>
    /// quest2_27: qué visor es, a partir de los textos que da el sistema. Lógica pura (sin Unity) con test en <c>HeadsetModelTests</c>;
    /// la llama <see cref="PlatformDetector"/> una vez al arrancar.
    /// <list type="bullet">
    /// <item><c>SystemInfo.deviceModel</c> en Android es «fabricante modelo»: «Oculus Quest 2», «Oculus Quest Pro», «Oculus Quest 3»,
    /// «Oculus Quest 3S» (algunas versiones dicen «Meta»). Con firmwares viejos el Quest 2 decía solo «Oculus Quest», igual que el Quest 1.</item>
    /// <item>El nombre del dispositivo de la cabeza (XR InputDevice) suele ser «Oculus Quest2», «Meta Quest Pro», «Meta Quest 3»…</item>
    /// <item>Nombres internos de Android: monterey (Quest 1), hollywood (Quest 2), seacliff (Pro), eureka (Quest 3), panther (Quest 3S).</item>
    /// <item>Si solo dice «Quest», desempata la GPU: Adreno 540 = Quest 1, Adreno 650 = Quest 2.</item>
    /// </list>
    /// Ante la duda devuelve <see cref="HeadsetKind.Unknown"/>, que no cambia nada (es el fallback seguro).
    /// </summary>
    public static class HeadsetModel
    {
        /// <summary>Detecta el visor con los textos disponibles (cualquiera puede ser null o vacío).</summary>
        public static HeadsetKind Detect(string deviceModel, string headDeviceName, string gpuName)
        {
            HeadsetKind kind = FromName(deviceModel);
            if (kind == HeadsetKind.Unknown || kind == HeadsetKind.Quest1) kind = Better(kind, FromName(headDeviceName));
            if (kind == HeadsetKind.Quest1 || (kind == HeadsetKind.Unknown && (SaysQuest(deviceModel) || SaysQuest(headDeviceName))))
            {
                // «Quest» a secas: el Quest 2 viejo decía lo mismo que el Quest 1. La GPU los separa.
                string gpu = Normalize(gpuName);
                if (gpu.Contains("adreno") && gpu.Contains("650")) return HeadsetKind.Quest2;
                if (gpu.Contains("adreno") && gpu.Contains("540")) return HeadsetKind.Quest1;
            }
            return kind;
        }

        /// <summary>Lo que dice un nombre solo. «Quest» sin número = Quest 1 (lo puede corregir otro texto o la GPU).</summary>
        public static HeadsetKind FromName(string name)
        {
            string n = Normalize(name);
            if (n.Length == 0) return HeadsetKind.Unknown;
            // Primero los nombres internos (no dependen de cómo escriba la marca).
            if (n.Contains("panther")) return HeadsetKind.Quest3S;
            if (n.Contains("eureka")) return HeadsetKind.Quest3;
            if (n.Contains("seacliff") || n.Contains("cambria")) return HeadsetKind.QuestPro;
            if (n.Contains("hollywood")) return HeadsetKind.Quest2;
            if (n.Contains("monterey")) return HeadsetKind.Quest1;
            int q = n.IndexOf("quest", System.StringComparison.Ordinal);
            if (q < 0) return HeadsetKind.Unknown;
            // Lo que sigue a «quest», sin espacios ni guiones: «3s», «3», «pro», «2»…
            string rest = n.Substring(q + 5).Replace(" ", "").Replace("-", "").Replace("_", "");
            if (rest.StartsWith("3s")) return HeadsetKind.Quest3S;
            if (rest.StartsWith("3")) return HeadsetKind.Quest3;
            if (rest.StartsWith("pro")) return HeadsetKind.QuestPro;
            if (rest.StartsWith("2")) return HeadsetKind.Quest2;
            if (rest.StartsWith("1") || rest.Length == 0 || !char.IsLetterOrDigit(rest[0])) return HeadsetKind.Quest1;
            return HeadsetKind.Unknown;
        }

        /// <summary>Quest 1 y Quest 2: la mitad de GPU (o menos) que el Quest 3. Arrancan en Bajo.</summary>
        public static bool IsLowEnd(HeadsetKind kind) => kind == HeadsetKind.Quest1 || kind == HeadsetKind.Quest2;

        /// <summary>Seguimiento de ojos: solo el Quest Pro (el foveated dinámico sigue la mirada solo ahí).</summary>
        public static bool HasEyeTracking(HeadsetKind kind) => kind == HeadsetKind.QuestPro;

        /// <summary>¿Puede tener seguimiento de ojos? Quest Pro o un visor que no se reconoció (no se le niega por las dudas).</summary>
        public static bool MayHaveEyeTracking(HeadsetKind kind) => kind == HeadsetKind.QuestPro || kind == HeadsetKind.Unknown;

        /// <summary>Passthrough en color: Quest Pro, Quest 3 y 3S (el Quest 2 lo tiene en blanco y negro). El juego hoy no lo usa.</summary>
        public static bool HasColorPassthrough(HeadsetKind kind) =>
            kind == HeadsetKind.QuestPro || kind == HeadsetKind.Quest3 || kind == HeadsetKind.Quest3S;

        /// <summary>
        /// Preset del primer arranque (sin ajustes guardados): Bajo (0) en un visor de pocas prestaciones; si no, el de la plataforma.
        /// </summary>
        public static int FirstRunPreset(bool vr, HeadsetKind kind, int platformDefault) =>
            vr && IsLowEnd(kind) ? 0 : platformDefault;

        /// <summary>Nombre para el registro y los avisos.</summary>
        public static string Label(HeadsetKind kind)
        {
            switch (kind)
            {
                case HeadsetKind.Quest1: return "Quest 1";
                case HeadsetKind.Quest2: return "Quest 2";
                case HeadsetKind.QuestPro: return "Quest Pro";
                case HeadsetKind.Quest3: return "Quest 3";
                case HeadsetKind.Quest3S: return "Quest 3S";
                default: return "desconocido";
            }
        }

        private static HeadsetKind Better(HeadsetKind a, HeadsetKind b)
        {
            if (b == HeadsetKind.Unknown) return a;
            if (a == HeadsetKind.Unknown) return b;
            return b != HeadsetKind.Quest1 ? b : a; // un nombre con número le gana a «Quest» a secas
        }

        private static bool SaysQuest(string s) => Normalize(s).Contains("quest");

        private static string Normalize(string s) => string.IsNullOrEmpty(s) ? "" : s.Trim().ToLowerInvariant();
    }
}
