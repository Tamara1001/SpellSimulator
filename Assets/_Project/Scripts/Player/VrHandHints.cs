using UnityEngine;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR manos] Pistas de primeras veces de los gestos (manos21; Tamara: «cuesta mucho recordar los gestos»). Usa <see cref="Hints"/>
    /// (tooltips-primeras18): cada pista sale junto a la mano en el momento en que sirve, unas pocas veces, y se apaga cuando el
    /// jugador hace el gesto. Temas <c>manos.*</c>; vuelven con «Volver a mostrar ayudas». Solo lee <see cref="VrHandInput"/> y el
    /// interactor; no cambia ningún gesto. Sin allocations por cuadro (los textos son constantes y solo se llama en los cambios).
    /// </summary>
    public class VrHandHints : MonoBehaviour
    {
        public const string Walk = "manos.caminar", Turn = "manos.girar", Grab = "manos.agarrar", Release = "manos.soltar",
            Draw = "manos.dibujar", Wrist = "manos.reloj", Teleport = "manos.teletransporte", Reach = "manos.alejar";
        /// <summary>Segundos mínimos entre dos muestras del mismo tema, y en el mundo antes de las pistas de caminar y del reloj.</summary>
        public const float TopicCooldown = 25f, WalkHintAfter = 8f, WristHintAfter = 40f, TurnHintAfterWalk = 3f;
        private const float Seconds = 6f;

        private const string WalkText = "Pellizcá en el aire con la mano izquierda y arrastrá: caminar (poco = despacio)";
        private const string TurnText = "Pulgar arriba con la derecha y golpe al costado: girar";
        private const string GrabText = "Cerrá la mano: agarrar";
        private const string ReleaseText = "Abrí la mano quieta: soltar · moviéndola rápido: lanzar";
        private const string DrawText = "Apoyá la punta en la hoja, o apuntá con la pluma y pellizcá: dibujar";
        private const string WristText = "Girá la muñeca como para mirar la hora: herramientas en la izquierda, botones en la derecha";
        private const string TeleportText = "Pellizcá ahora: teletransporte";
        private const string ReachText = "Pellizcá la hoja con la otra mano y arrastrá: alejarla o acercarla";

        private VrHandInput hands;
        private PlayerInteractor interactor;
        private PlayerInputReader input;
        private readonly float[] nextShow = new float[8];
        private float inWorldFor;
        private float walkedAt = -100f;
        private bool walkHintedOnce;
        private readonly bool[] hadNear = new bool[2], held = new bool[2], hadPen = new bool[2];
        private bool walking, aiming;
        private int teleports;

        public void Init(VrHandInput source, PlayerInteractor owner, PlayerInputReader reader)
        {
            hands = source;
            interactor = owner;
            input = reader;
            teleports = VrHandTeleport.Count;
        }

        private void Update()
        {
            if (hands == null || input == null || !PlatformDetector.HandsActive || UI.MainMenu.IsActive || input.Gate != InputGate.Full)
            {
                inWorldFor = 0f;
                return;
            }
            inWorldFor += Time.unscaledDeltaTime;
            bool mainRight = hands.MainRight;
            VrHandInput.Hand free = hands.Get(!mainRight), main = hands.Get(mainRight);

            // Caminar: al rato de estar en el mundo; se aprende caminando medio segundo.
            bool nowWalking = free.Tracked && free.Walking && free.Stick.sqrMagnitude > 0.01f;
            if (nowWalking && !walking) walkedAt = Time.unscaledTime;
            if (walking && nowWalking && Time.unscaledTime - walkedAt > 0.5f && !walkHintedOnce) { walkHintedOnce = true; Hints.Done(Walk); }
            if (walking && !nowWalking) walkedAt = Time.unscaledTime;
            walking = nowWalking;
            if (inWorldFor > WalkHintAfter && !walking) Try(0, Walk, WalkText, !mainRight);

            // Girar: después de caminar un poco; se aprende girando.
            if (main.Tracked && main.ThumbUp && Mathf.Abs(main.Stick.x) > 0.6f) Hints.Done(Turn);
            if (!walking && walkHintedOnce && Time.unscaledTime - walkedAt > TurnHintAfterWalk && Time.unscaledTime - walkedAt < TurnHintAfterWalk + 2f)
                Try(1, Turn, TurnText, mainRight);

            for (int i = 0; i < 2; i++)
            {
                bool right = i == 1;
                VrHandInput.Hand hand = hands.Get(right);
                if (!hand.Tracked) continue;
                // Agarrar: cuando la mano llega al lado de algo agarrable; se aprende cerrándola ahí.
                bool near = hand.Near != null;
                if (near && !hadNear[i] && !hand.Grip) Try(2, Grab, GrabText, right);
                hadNear[i] = near;
                bool holds = interactor != null && interactor.VrHandHoldsOther(right);
                if (holds && !held[i])
                {
                    Hints.Done(Grab);
                    if (interactor.HandHoldsReachSheet(right)) Try(7, Reach, ReachText, !right);
                    else Try(3, Release, ReleaseText, right);
                }
                if (hand.Pinch == VrHandInput.PinchUse.Reach) Hints.Done(Reach);
                if (!holds && held[i]) Hints.Done(Release);
                held[i] = holds;
                // Dibujar: al tomar la pluma; se aprende dibujando.
                bool pen = hands.HoldsPenIn(right);
                if (pen && !hadPen[i]) Try(4, Draw, DrawText, right);
                hadPen[i] = pen;
                if (pen && (World.PhysicalTool.TipPressing || hand.Trigger > 0f)) Hints.Done(Draw);
            }

            // Reloj: al rato; se aprende mirándolo.
            if (VrWristGesture.IsOpen(false) || VrWristGesture.IsOpen(true)) Hints.Done(Wrist);
            else if (inWorldFor > WristHintAfter) Try(5, Wrist, WristText, false);

            // Teletransporte: con el arco a la vista; se aprende yendo.
            bool arc = free.Tracked && free.Gesture.Point && !hands.NearCanvas;
            if (arc && !aiming) Try(6, Teleport, TeleportText, !mainRight);
            aiming = arc;
            if (VrHandTeleport.Count != teleports) { teleports = VrHandTeleport.Count; Hints.Done(Teleport); }
        }

        private void Try(int slot, string topic, string text, bool right)
        {
            if (Time.unscaledTime < nextShow[slot]) return;
            nextShow[slot] = Time.unscaledTime + TopicCooldown;
            Hints.Show(topic, text, Seconds, right ? HandType.Right : HandType.Left);
        }
    }
}
