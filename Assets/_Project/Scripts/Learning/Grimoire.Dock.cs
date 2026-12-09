using System;
using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Grimorio (ver Grimoire.cs): parte «Dock», Laboratorio 20 (L20d). El MISMO grimorio del jugador se puede acoplar abierto sobre
    /// un atril (lo pide el laboratorio con <see cref="OpenDocked"/>), y la página de un glifo muestra «Probar» cuando alguien
    /// escucha (<see cref="GlyphTryAvailable"/>): el laboratorio elige ese glifo en el sello. El libro no conoce al laboratorio:
    /// solo avisa por evento.
    /// </summary>
    public partial class Grimoire
    {
        /// <summary>«Probar» en la página de un glifo: el id del glifo. Lo escucha el atril del laboratorio.</summary>
        public static event Action<string> GlyphTryRequested;

        /// <summary>¿Se muestra «Probar» para este glifo? Null (nadie escucha) = no se muestra. Se consulta al armar la página.</summary>
        public static Func<string, bool> GlyphTryAvailable;

        /// <summary>
        /// Abre el libro (o lo trae, si estaba abierto: lo suelta de la mano, del modo fijo o del movedor) en esa pose y en esa pantalla.
        /// Queda flotando ahí como al abrirlo normalmente: se puede agarrar, y vuelve al inventario si el jugador se aleja.
        /// </summary>
        public void OpenDocked(Vector3 position, Quaternion rotation, GrimoireScreen at)
        {
            if (IsOpen) Close();
            Open();
            if (!IsOpen) return;
            root.SetPositionAndRotation(position, rotation);
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
            if (at != screen) Go(at);
        }

        /// <summary>¿El libro está abierto a menos de <paramref name="tolerance"/> m de ese punto? (para el harness)</summary>
        public bool IsOpenNear(Vector3 position, float tolerance) =>
            IsOpen && root != null && (root.position - position).sqrMagnitude <= tolerance * tolerance;

        private static bool CanTryGlyph(string id) => GlyphTryAvailable != null && GlyphTryAvailable(id);

        private static void TryGlyph(string id) => GlyphTryRequested?.Invoke(id);
    }
}
