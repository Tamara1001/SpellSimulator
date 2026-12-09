using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Cuántas veces se usó con éxito cada control, por dispositivo, guardado en PlayerPrefs. Con <see cref="ControlHintMath.LearnUses"/>
    /// usos el renglón de la chuleta (VR) o la pista del panel de contexto (PC) se apaga y no vuelve, salvo con <see cref="ResetAll"/>
    /// («Volver a mostrar» en Ajustes). Lo alimentan <see cref="ActionFeedback.Done"/> y <see cref="ControlHintTracker"/>.
    /// <see cref="Changed"/> avisa solo cuando algo se aprende o se reinicia (no en cada uso), así la HUD rearma sus textos pocas veces.
    /// </summary>
    public static class ControlHintProgress
    {
        private const string PrefsKey = "controlHints.v1";

        private static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        // Claves armadas una vez por (dispositivo, acción): consultar no aloca.
        private static readonly Dictionary<int, string> keyCache = new Dictionary<int, string>();
        private static bool loaded;

        /// <summary>Se aprendió un control o se reiniciaron las ayudas.</summary>
        public static event Action Changed;

        /// <summary>Con qué se está jugando ahora.</summary>
        public static HintDevice CurrentDevice =>
            !PlatformDetector.IsVR ? HintDevice.Pc : PlatformDetector.HandsActive ? HintDevice.Hands : HintDevice.Controllers;

        /// <summary>
        /// ui25-textos: el texto del dispositivo en uso para avisos y pistas (PC, mandos o manos; lo que falta cae al anterior, ver
        /// <see cref="World.DeviceTextMath"/>). Así los avisos de la HUD no muestran teclas de PC en VR ni gatillos con las manos.
        /// </summary>
        public static string Text(string pc, string controllers, string hands = null) =>
            World.DeviceTextMath.For(CurrentDevice, pc, controllers, hands);

        /// <summary>Hay algo aprendido (la fila de Ajustes ofrece «Volver a mostrar»).</summary>
        public static bool AnyLearned
        {
            get
            {
                Load();
                foreach (int n in counts.Values) if (ControlHintMath.IsLearned(n)) return true;
                return HintMemory.AnyRecorded; // pistas de primeras veces (tooltips-primeras18)
            }
        }

        /// <summary>Un uso con éxito de <paramref name="action"/> en el dispositivo actual.</summary>
        public static void Record(PlayerAction action) => Record(action, CurrentDevice);

        public static void Record(PlayerAction action, HintDevice device)
        {
            HintMemory.CountDone(HintMemory.ActionTopic(action)); // pistas de primeras veces (tooltips-primeras18), en cualquier dispositivo
            Load();
            string key = KeyOf(device, action);
            counts.TryGetValue(key, out int n);
            if (ControlHintMath.IsLearned(n)) return; // ya aprendido: no se cuenta más ni se guarda
            counts[key] = n + 1;
            PlayerPrefs.SetString(PrefsKey, ControlHintMath.Serialize(counts));
            if (!ControlHintMath.IsLearned(n + 1)) return;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>True si ese control ya se aprendió en el dispositivo actual.</summary>
        public static bool IsLearned(PlayerAction action) => IsLearned(action, CurrentDevice);

        public static bool IsLearned(PlayerAction action, HintDevice device)
        {
            Load();
            return counts.TryGetValue(KeyOf(device, action), out int n) && ControlHintMath.IsLearned(n);
        }

        /// <summary>Usos contados (harness y tests de humo).</summary>
        public static int Uses(PlayerAction action, HintDevice device)
        {
            Load();
            return counts.TryGetValue(KeyOf(device, action), out int n) ? n : 0;
        }

        /// <summary>«Volver a mostrar las ayudas»: todos los contadores en cero.</summary>
        public static void ResetAll()
        {
            Load();
            counts.Clear();
            PlayerPrefs.DeleteKey(PrefsKey);
            HintMemory.ResetAll(); // y las pistas de primeras veces (tooltips-primeras18)
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            ControlHintMath.Parse(PlayerPrefs.GetString(PrefsKey, ""), counts);
        }

        private static string KeyOf(HintDevice device, PlayerAction action)
        {
            int id = (int)device * 64 + (int)action;
            if (!keyCache.TryGetValue(id, out string key))
            {
                key = ControlHintMath.Key(device, action);
                keyCache[id] = key;
            }
            return key;
        }
    }
}
