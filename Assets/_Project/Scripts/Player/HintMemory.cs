using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Memoria de las «pistas por tema», guardada entre partidas en PlayerPrefs (tooltips-primeras18). Cada tema cuenta cuántas veces
    /// se mostró su pista y cuántas veces el jugador hizo la acción con éxito; las reglas están en <see cref="HintMemoryMath"/>.
    /// La usan <see cref="Hints"/> (pistas contextuales: al agarrar o abrir algo) y las pistas de lo apuntado (<see cref="HintTopics"/>).
    /// «Volver a mostrar ayudas» la limpia por <see cref="ControlHintProgress.ResetAll"/>. Consultar no aloca (temas constantes).
    /// </summary>
    public static class HintMemory
    {
        private const string PrefsKey = "hintMemory.v1";

        private static readonly Dictionary<string, HintCount> counts = new Dictionary<string, HintCount>();
        private static readonly string[] actionTopics = new string[64];
        private static bool loaded;

        /// <summary>Se sumó un éxito o se reinició todo (la HUD rearma sus pistas).</summary>
        public static event Action Changed;

        /// <summary>Hay algo contado (la fila «Volver a mostrar ayudas» tiene sentido).</summary>
        public static bool AnyRecorded
        {
            get { Load(); return counts.Count > 0; }
        }

        /// <summary>Tema de los éxitos de una acción de <see cref="ActionFeedback"/> («accion.Reload»). Cacheado: no aloca.</summary>
        public static string ActionTopic(PlayerAction action)
        {
            int i = (int)action;
            if (i < 0 || i >= actionTopics.Length) return "accion." + action;
            return actionTopics[i] ??= "accion." + action;
        }

        public static HintCount Get(string topic)
        {
            Load();
            return topic != null && counts.TryGetValue(topic, out HintCount c) ? c : default;
        }

        /// <summary>True si la pista del tema todavía se muestra (ver <see cref="HintMemoryMath.Pending"/>).</summary>
        public static bool Pending(string topic, int maxShows, int maxDones) => HintMemoryMath.Pending(Get(topic), maxShows, maxDones);

        /// <summary>Se mostró la pista del tema una vez.</summary>
        public static void CountShow(string topic)
        {
            if (string.IsNullOrEmpty(topic)) return;
            HintCount c = Get(topic);
            if (!HintMemoryMath.Bump(ref c.Shows)) return;
            counts[topic] = c;
            PlayerPrefs.SetString(PrefsKey, HintMemoryMath.Serialize(counts));
        }

        /// <summary>El jugador hizo con éxito la acción del tema.</summary>
        public static void CountDone(string topic)
        {
            if (string.IsNullOrEmpty(topic)) return;
            HintCount c = Get(topic);
            if (!HintMemoryMath.Bump(ref c.Dones)) return;
            counts[topic] = c;
            PlayerPrefs.SetString(PrefsKey, HintMemoryMath.Serialize(counts));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Todo en cero: las pistas vuelven a salir.</summary>
        public static void ResetAll()
        {
            Load();
            counts.Clear();
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            HintMemoryMath.Parse(PlayerPrefs.GetString(PrefsKey, ""), counts);
        }
    }
}
