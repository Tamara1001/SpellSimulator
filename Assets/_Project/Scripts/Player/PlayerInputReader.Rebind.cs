using System;
using System.Collections.Generic;
using SpellSimulator.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Teclas de PC reasignables (Ajustes → Teclas). Usa los rebinds del Input System (<c>ApplyBindingOverride</c> y
    /// <c>PerformInteractiveRebinding</c>) sobre la primera tecla de cada accion; las teclas fijas (Ctrl, Esc, G, Ctrl+Z, flechas, mouse,
    /// mando, VR) no se tocan. Se guarda en PlayerPrefs como <c>id=tecla;...</c> (<see cref="KeyBindingTable"/>) y no con
    /// <c>SaveBindingOverridesAsJson</c>: las acciones se crean por codigo y sus ids de binding cambian en cada arranque, asi que ese JSON
    /// no volveria a coincidir. Los textos con marcas <c>{k:id}</c> pasan por <see cref="Resolve"/> para mostrar la tecla vigente.
    /// </summary>
    public partial class PlayerInputReader
    {
        private const string KeysPrefsKey = "SpellSim.KeyBindings";
        private static Dictionary<string, string> keyOverrides;
        private InputActionRebindingExtensions.RebindingOperation rebindOp;
        private int rebindEndFrame = -10;

        /// <summary>Se reasigno o se restauro alguna tecla (los textos que la muestran se refrescan).</summary>
        public static event Action KeysChanged;

        /// <summary>Hay una reasignacion en curso (o acaba de terminar este cuadro): el menu no debe tomar el teclado.</summary>
        public bool RebindBusy => rebindOp != null || Time.frameCount <= rebindEndFrame + 1;

        private static Dictionary<string, string> Overrides =>
            keyOverrides ??= KeyBindingTable.Deserialize(PlayerPrefs.GetString(KeysPrefsKey, ""));

        /// <summary>Tecla vigente de una accion (nombre del Input System: <c>e</c>, <c>leftShift</c>).</summary>
        public static string KeyOf(string id) => Overrides.TryGetValue(id, out string k) ? k : KeyBindingTable.DefaultKey(id);

        /// <summary>Tecla vigente como se escribe en pantalla (E, Shift izq.).</summary>
        public static string KeyLabel(string id) => KeyBindingTable.Display(KeyOf(id));

        /// <summary>Cambia las marcas <c>{k:id}</c> de un texto por la tecla vigente.</summary>
        public static string Resolve(string text) => KeyBindingTable.Resolve(text, KeyOf);

        /// <summary>¿Alguna tecla difiere de la de fabrica?</summary>
        public static bool AnyKeyChanged => Overrides.Count > 0;

        private InputAction ActionFor(string id, out int index)
        {
            index = 0;
            switch (id)
            {
                case "moveup": index = 1; return moveAction;
                case "movedown": index = 2; return moveAction;
                case "moveleft": index = 3; return moveAction;
                case "moveright": index = 4; return moveAction;
                case "jump": return jumpAction;
                case "run": return runAction;
                case "crouch": return crouchKeyAction;
                case "zoom": return zoomAction;
                case "interact": return interactAction;
                case "reload": return reloadAction;
                case "ink": return inkCycleAction;
                case "throw": return throwAction;
                case "flip": return flipAction;
                case "focus": return focusAction;
                case "book": return bookAction;
                case "bookfocus": return bookFocusAction;
                case "pageprev": return pagePrevAction;
                case "pagenext": return pageNextAction;
                case "hotbar1": return hotbarActions[0];
                case "hotbar2": return hotbarActions[1];
                case "hotbar3": return hotbarActions[2];
                case "reset": return resetWorldAction;
                case "debug": return debugAction;
            }
            return null;
        }

        /// <summary>Pone en cada accion la tecla vigente. Lo llama Awake (despues de armar las acciones) y las operaciones de abajo.</summary>
        private void ApplyKeyBindings()
        {
            foreach (KeyBindingInfo info in KeyBindingTable.All)
            {
                InputAction action = ActionFor(info.Id, out int index);
                if (action == null) continue;
                string key = KeyOf(info.Id);
                if (key == info.DefaultKey) action.RemoveBindingOverride(index);
                else action.ApplyBindingOverride(index, KeyBindingTable.Path(key));
            }
        }

        /// <summary>[Harness] Tecla que tiene de verdad la accion en el Input System (despues del override), o "" si no existe.</summary>
        public string BoundKey(string id)
        {
            InputAction action = ActionFor(id, out int index);
            return action == null ? "" : KeyBindingTable.KeyOfPath(action.bindings[index].effectivePath);
        }

        private static void SaveKeyBindings()
        {
            PlayerPrefs.SetString(KeysPrefsKey, KeyBindingTable.Serialize(Overrides));
            PlayerPrefs.Save();
        }

        /// <summary>[Harness] Vuelve a leer lo guardado y lo aplica (como reabrir el juego).</summary>
        public void ReloadKeyBindings()
        {
            keyOverrides = null;
            ApplyKeyBindings();
            KeysChanged?.Invoke();
        }

        /// <summary>Pone <paramref name="key"/> en la accion; si otra la tenia, se intercambian (nunca quedan dos acciones con la misma tecla).</summary>
        public void SetKey(string id, string key)
        {
            if (ActionFor(id, out _) == null || string.IsNullOrEmpty(key)) return;
            string old = KeyOf(id);
            if (old == key) return;
            foreach (KeyBindingInfo other in KeyBindingTable.All)
                if (other.Id != id && KeyOf(other.Id) == key) StoreKey(other.Id, old);
            StoreKey(id, key);
            ApplyKeyBindings();
            SaveKeyBindings();
            KeysChanged?.Invoke();
        }

        private static void StoreKey(string id, string key)
        {
            if (key == KeyBindingTable.DefaultKey(id)) Overrides.Remove(id);
            else Overrides[id] = key;
        }

        /// <summary>Vuelve todas las teclas a las de fabrica y borra lo guardado.</summary>
        public void RestoreKeyBindings()
        {
            Overrides.Clear();
            ApplyKeyBindings();
            SaveKeyBindings();
            KeysChanged?.Invoke();
        }

        /// <summary>
        /// Espera la proxima tecla (Esc cancela) y se la asigna a <paramref name="id"/>. <paramref name="done"/> recibe el nombre de la
        /// tecla nueva, o null si se cancelo. Una tecla ya usada por otra accion se intercambia (<see cref="SetKey"/>).
        /// </summary>
        public void BeginRebind(string id, Action<string> done)
        {
            InputAction action = ActionFor(id, out int index);
            if (action == null || rebindOp != null) { done?.Invoke(null); return; }
            action.Disable();
            rebindOp = action.PerformInteractiveRebinding(index)
                .WithControlsHavingToMatchPath("<Keyboard>")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.05f)
                .OnComplete(op =>
                {
                    string key = KeyBindingTable.KeyOfPath(op.selectedControl != null ? op.selectedControl.path : "");
                    FinishRebind(action, index);
                    // PerformInteractiveRebinding ya dejo su override en la accion; SetKey lo normaliza (intercambio y guardado).
                    if (!string.IsNullOrEmpty(key)) SetKey(id, key); else ApplyKeyBindings();
                    done?.Invoke(string.IsNullOrEmpty(key) ? null : key);
                })
                .OnCancel(op =>
                {
                    FinishRebind(action, index);
                    ApplyKeyBindings();
                    done?.Invoke(null);
                })
                .Start();
        }

        /// <summary>Corta una reasignación en curso (dispara su OnCancel: la acción vuelve a quedar prendida y con su tecla).</summary>
        public void CancelRebind() => rebindOp?.Cancel();

        private void FinishRebind(InputAction action, int index)
        {
            rebindOp?.Dispose();
            rebindOp = null;
            rebindEndFrame = Time.frameCount;
            action.Enable();
        }
    }
}
