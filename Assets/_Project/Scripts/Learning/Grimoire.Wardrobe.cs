using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>Grimorio (ver Grimoire.cs): parte «Wardrobe», el vestidor del espejo (Tamara, 2026-12-07).</summary>
    public partial class Grimoire
    {
        /// <summary>Corrimiento a la derecha de la vista (m) del libro abierto desde el espejo: el reflejo queda a la izquierda, a la vista.</summary>
        private const float WardrobeSide = 0.42f;

        /// <summary>
        /// Abre el libro en la pagina Personalizar (editor de personaje de Damian), corrido a la derecha y girado hacia el jugador
        /// para que el espejo siga a la vista: los cambios se ven en vivo en el reflejo. «Listo» lo cierra. Lo llama
        /// <see cref="MirrorWardrobe"/> (E en PC, gatillo apuntando en VR). Es la unica entrada al editor.
        /// </summary>
        public void OpenCharacter()
        {
            if (IsOpen) Close(); // suelta la mano, el modo fijo o el movedor y lo vuelve a poner frente al jugador
            Open();
            if (!IsOpen || viewer == null) return;
            Transform cam = viewer.transform;
            // Mismo lugar que eligió Open() (delante de la pared o girado; paneles24), corrido al costado del espejo.
            Vector3 flat = Vector3.ProjectOnPlane(root.position - cam.position, Vector3.up);
            float along = flat.magnitude;
            flat = along < 0.01f ? Vector3.forward : flat / along;
            Vector3 right = Vector3.Cross(Vector3.up, flat);
            root.position = cam.position + flat * along + right * WardrobeSide + Vector3.down * openDrop;
            // Su cara visible es -Z local: el frente mira del jugador hacia el libro, como en Open().
            Vector3 face = Vector3.ProjectOnPlane(root.position - cam.position, Vector3.up).normalized;
            root.rotation = Quaternion.LookRotation(face, Vector3.up) * Quaternion.Euler(openTilt, 0f, 0f);
            Show(GrimoireScreen.Character);
        }
    }
}
