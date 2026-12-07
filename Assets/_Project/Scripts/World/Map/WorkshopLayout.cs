using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Taller del bazar sur: el extremo oeste del arco de puestos. Mesa de herramientas (plantillas de plumas y tinteros, cinturon),
    /// caballete, lienzo gigante y el papel de plantilla. Reemplaza al entrenamiento base (2026-12-06). Logica pura: local
    /// (x = derecha, y = adelante, metros) a mundo XZ. Adelante = hacia afuera del Archivo (el jugador llega desde el centro).
    /// </summary>
    public static class WorkshopLayout
    {
        /// <summary>Origen del taller (angulo -123,8 grados, radio 18,6 m desde el centro del Archivo).</summary>
        public static readonly Vector2 Origin = ValleyShape.ArchiveCenter + new Vector2(-10.35f, -15.46f);
        /// <summary>Frente unitario en XZ: hacia afuera del Archivo.</summary>
        public static readonly Vector2 Forward = new Vector2(-0.5563f, -0.8310f);

        // Desplazamientos locales (derecha, adelante) desde el origen del taller.
        public static readonly Vector2 ToolTable = new Vector2(0f, 0f);
        public static readonly Vector2 Easel = new Vector2(2.2f, 0.2f);
        public static readonly Vector2 GiantStand = new Vector2(-2.6f, 0.4f);
        public static readonly Vector2 GiantPaper = new Vector2(0f, -2.3f);
        public static readonly Vector2 PaperCanvas = new Vector2(0f, 1.4f);
        /// <summary>Punto hacia el que mira el lienzo gigante.</summary>
        public static readonly Vector2 Facing = new Vector2(0f, -3f);

        /// <summary>Rumbo (grados, 0 = +Z, 90 = +X) del frente del taller.</summary>
        public static float YawDegrees => TrainingLayout.YawOf(Forward);

        /// <summary>Local (derecha, adelante) a mundo XZ en el taller del bazar.</summary>
        public static Vector2 ToWorld(Vector2 local) => TrainingLayout.ToWorld(Origin, Forward, local);

        /// <summary>Desplazamiento local (x derecha, y alto, z adelante) rotado al mundo; la altura no cambia.</summary>
        public static Vector3 Offset(Vector3 local)
        {
            Vector2 w = TrainingLayout.ToWorld(Vector2.zero, Forward, new Vector2(local.x, local.z));
            return new Vector3(w.x, local.y, w.y);
        }
    }
}
