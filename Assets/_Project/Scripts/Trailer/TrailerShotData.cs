using System;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Tomas del trailer como datos (<c>Data/Trailer/shots.json</c>, ver Docs/TRAILER_PLAN.md). Se leen con JsonUtility: los vectores
    /// son arreglos de 3 floats. Las posiciones son relativas al ancla de la toma (por defecto, donde arranca el jugador), así la toma
    /// sobrevive a que se regenere el mapa.
    /// </summary>
    [Serializable]
    public sealed class TrailerShotList
    {
        public TrailerShot[] shots = new TrailerShot[0];
    }

    [Serializable]
    public sealed class TrailerShot
    {
        /// <summary>Nombre del clip (<c>&lt;id&gt;.mp4</c>).</summary>
        public string id = "toma";
        /// <summary>Duración grabada, en segundos.</summary>
        public float seconds = 8f;
        /// <summary>Segundos que corre la toma antes de empezar a grabar (que se acomoden la cámara y la física).</summary>
        public float preroll = 0.5f;
        /// <summary>Ancla de las posiciones: <c>"player"</c> (donde arranca el jugador) o <c>"world"</c> (coordenadas del mundo).</summary>
        public string anchor = "player";
        /// <summary>Desplazamiento del ancla (m), por si la toma pasa en otro lado del mapa.</summary>
        public float[] offset = new float[0];
        public TrailerActorSpec[] actors = new TrailerActorSpec[0];
        /// <summary>Si no está vacío, usa los actores de esa otra toma (la misma escena vista con otra cámara).</summary>
        public string actorsFrom = "";
        public TrailerCameraSpec camera = new TrailerCameraSpec();
        /// <summary>
        /// Entrada grabada que se reproduce en la toma (nombre del archivo en <c>Data/Trailer/Input/</c>, sin extensión); vacío = sin
        /// entrada. Se graba con «Trailer → Grabar entrada…».
        /// </summary>
        public string input = "";
        /// <summary>Toma grabada en el visor (<c>input</c> termina en .vrtake, ruta bajo <c>Recordings/</c>): segundo desde el que se repite.</summary>
        public float inputFrom;
        /// <summary>Cámara <c>player</c>: dónde arranca el jugador (relativo al ancla; vacío = donde esté) y hacia dónde mira.</summary>
        public float[] playerStart = new float[0];
        public float playerYaw;
    }

    [Serializable]
    public sealed class TrailerActorSpec
    {
        public string name = "Actor";
        /// <summary>Aspecto (pelo, cara, color de pelo, túnica, capa y piel), como AvatarOption.</summary>
        public int[] look = new int[0];
        /// <summary>Posición de inicio relativa al ancla (m). La altura se apoya sola en el piso.</summary>
        public float[] start = new float[0];
        /// <summary>Hacia dónde mira al empezar (grados, 0 = +Z).</summary>
        public float yaw;
        /// <summary>Lienzo de la escena que se clona para sostener (nombre del objeto).</summary>
        public string canvas = "PaperCanvas";
        /// <summary>
        /// <c>"hands"</c> (lo sostiene) o <c>"float"</c>: al empezar a dibujar lo suelta y queda flotando derecho delante (fijado en el
        /// aire, como en el juego); dibuja y lanza desde ahí.
        /// </summary>
        public string canvasHold = "hands";
        /// <summary>Lo acompaña un Brushbuddy (el gusano de tinta): lo sigue, lo mira y festeja cada hechizo.</summary>
        public bool buddy;
        public TrailerActionSpec[] actions = new TrailerActionSpec[0];
        /// <summary>
        /// Partida grabada que repite en vez de <see cref="actions"/> (Docs/TRAILER_GUION.md): ruta bajo <c>Recordings/</c> sin <c>.json</c>,
        /// p. ej. <c>"Partida/20261210-1530/acto1"</c>. Repite la pose, la tinta y los hechizos de Tamara desde <see cref="replayFrom"/>
        /// hasta <see cref="replayTo"/> (s del acto; 0 = hasta el final). Sin <see cref="start"/>, en el mismo lugar; con <see cref="start"/>,
        /// el recorrido se lleva ahí, girado <see cref="replayTurn"/> grados. Sin <see cref="look"/>, la ropa de Tamara con las paletas
        /// corridas según <see cref="replayVariant"/> (0 = igual a la suya).
        /// </summary>
        public string replay = "";
        public float replayFrom, replayTo, replayTurn;
        public int replayVariant;
    }

    /// <summary>Una acción de un actor. <see cref="type"/>: walk, face, draw, cast o idle.</summary>
    [Serializable]
    public sealed class TrailerActionSpec
    {
        public string type = "idle";
        /// <summary>walk: destino relativo al ancla.</summary>
        public float[] to = new float[0];
        /// <summary>face: giro en grados.</summary>
        public float yaw;
        /// <summary>draw: sigilo del sello.</summary>
        public string sigil = "";
        /// <summary>draw: signos alrededor del sigilo.</summary>
        public TrailerSignSpec[] signs = new TrailerSignSpec[0];
        /// <summary>draw: hueco del anillo (0 = cerrado y activo).</summary>
        public float gap;
        /// <summary>Duración (idle, draw, face). En walk, si es 0 se usa la velocidad.</summary>
        public float seconds = 1f;
        /// <summary>walk: velocidad (m/s).</summary>
        public float speed = 1.4f;
        /// <summary>cast: blanco relativo al ancla (vacío = derecho adelante). El actor gira hacia él y levanta el lienzo de frente.</summary>
        public float[] at = new float[0];
    }

    [Serializable]
    public sealed class TrailerSignSpec
    {
        public string id = "";
        /// <summary>Ángulo en el anillo (grados, 0 = derecha, 90 = arriba).</summary>
        public float angle;
        /// <summary>Giro extra del signo (0 = hacia adentro).</summary>
        public float turn;
    }

    [Serializable]
    public sealed class TrailerCameraSpec
    {
        /// <summary>
        /// <c>"spectator"</c> (una toma del modo espectador), <c>"path"</c> (recorrido entre poses), <c>"actor"</c> (primera persona de un
        /// actor), <c>"player"</c> (la cámara del jugador, para las tomas con entrada de PC grabada) o <c>"vr"</c> (el rig de VR con la entrada de
        /// VR grabada; sin visor filma una cámara estabilizada que sigue la cabeza).
        /// </summary>
        public string mode = "spectator";
        /// <summary>
        /// <c>"orbit"</c>: centro (relativo al ancla), radio y altura (m), ángulos de inicio y fin (grados; 0 = al norte del centro, crece
        /// hacia el este) y altura del punto que mira. Recorre los ángulos durante la toma, con arranque y frenado suaves.
        /// </summary>
        public float[] center = new float[0];
        public float radius = 20f, height = 8f, from, to = 30f, lookHeight = 2f;
        /// <summary>spectator: Free, ThirdPerson, FirstPerson, Group, Aerial o Point.</summary>
        public string shot = "Aerial";
        /// <summary>spectator/actor: índice del actor que se sigue (-1 = ninguno).</summary>
        public int actor = -1;
        /// <summary>spectator: director automático.</summary>
        public bool director;
        /// <summary>path: poses de la cámara (posición relativa al ancla y giro en grados) con su tiempo.</summary>
        public TrailerCameraKey[] keys = new TrailerCameraKey[0];
        /// <summary>Campo de visión (0 = el de la cámara).</summary>
        public float fov;
    }

    [Serializable]
    public sealed class TrailerCameraKey
    {
        public float t;
        public float[] position = new float[0];
        public float[] euler = new float[0];
    }
}
