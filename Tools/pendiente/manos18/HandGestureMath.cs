using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Puntos de una mano rastreada (espacio de rastreo, metros). Solo lo que necesitan los gestos.</summary>
    public struct HandSample
    {
        public Vector3 Wrist;
        public Vector3 ThumbTip, IndexTip, MiddleTip, RingTip, LittleTip;
        public Vector3 IndexKnuckle, MiddleKnuckle, RingKnuckle, LittleKnuckle;
        /// <summary>Falange media del dedo mayor (donde el pulgar «toca el costado» para teletransportarse).</summary>
        public Vector3 MiddleMid;
    }

    /// <summary>Estado de los gestos de una mano entre cuadros (para la histeresis).</summary>
    public struct HandGestureState
    {
        public bool Fist, IndexPinch, MiddlePinch;
        /// <summary>Señalar: indice estirado y mayor, anular y meñique doblados (apunta el teletransporte).</summary>
        public bool Point;
        /// <summary>Señalando, el pulgar toca el costado del dedo mayor (confirma el teletransporte).</summary>
        public bool ThumbTap;
    }

    /// <summary>
    /// Deteccion pura de gestos de manos (Docs/MANOS_QUEST_PLAN.md §8). Prioridad: puño &gt; señalar &gt; pellizco del mayor &gt;
    /// pellizco del indice.
    /// Todos con histeresis. Sin escena: se testea en EditMode.
    /// </summary>
    public static class HandGestureMath
    {
        /// <summary>Distancia pulgar-yema (m) a la que empieza y a la que se corta el pellizco.</summary>
        public const float PinchOn = 0.02f, PinchOff = 0.035f;
        /// <summary>Cuanto se estira un dedo (yema-muñeca / nudillo-muñeca): doblado por debajo de On, deja de estarlo sobre Off.</summary>
        public const float CurlOn = 1.3f, CurlOff = 1.5f;
        /// <summary>
        /// Puño al lado de algo agarrable (manos6): empieza antes, con los dedos a medio cerrar (sobre una caja, un libro o la mesa no
        /// cierran del todo). Se corta igual que el puño (<see cref="CurlOff"/>).
        /// </summary>
        public const float CurlOnNear = 1.42f;
        /// <summary>Agarre cercano: radio (m) de búsqueda y cuánto se corre el centro desde la palma hacia donde cierran los dedos.</summary>
        public const float NearRadius = 0.11f, NearReach = 0.035f;
        /// <summary>Pellizco que agarra un lápiz, pluma o pincel: radio (m) alrededor del punto de pinza.</summary>
        public const float PenGrabRadius = 0.04f;
        /// <summary>Joystick virtual: zona muerta y recorrido completo (m). Antes 2 y 9 cm: había que estirar mucho el brazo para ir rápido.</summary>
        public const float StickDeadZone = 0.015f, StickRange = 0.07f;
        /// <summary>Caminar: arrastrar más que esto (m, en horizontal) desde donde empezó el pellizco = correr (como Shift).</summary>
        public const float RunRange = 0.11f;
        /// <summary>Coseno entre la normal de la palma y la direccion a los ojos para «palma hacia la cara».</summary>
        public const float PalmFacing = 0.7f;
        /// <summary>Señalar: el indice cuenta como estirado sobre On y deja de estarlo bajo Off (misma medida que el puño).</summary>
        public const float PointOn = 1.5f, PointOff = 1.35f;
        /// <summary>Señalar: los otros tres dedos cuentan como doblados bajo On (y dejan de estarlo sobre Off). Más flojo que el puño.</summary>
        public const float PointCurlOn = 1.42f, PointCurlOff = 1.58f;
        /// <summary>Distancia (m) yema del pulgar - falange media del mayor para el toque que confirma.</summary>
        public const float TapOn = 0.035f, TapOff = 0.05f;
        /// <summary>«Soltar un ave»: palma hacia arriba (normal.y minima) y subida suave (m/s minima y velocidad maxima).</summary>
        public const float FloatPalmUp = 0.6f, FloatMinRise = 0.05f, FloatMaxSpeed = 0.9f;

        /// <summary>
        /// Abrir la mano con la palma hacia arriba subiendola suave, sin velocidad de tiro, deja flotando lo agarrado (en mundo:
        /// normal de la palma y velocidad de la mano).
        /// </summary>
        public static bool IsFloatRelease(Vector3 palmNormal, Vector3 palmVelocity) =>
            palmNormal.normalized.y >= FloatPalmUp && palmVelocity.y >= FloatMinRise && palmVelocity.magnitude <= FloatMaxSpeed;

        public static float Extension(Vector3 wrist, Vector3 knuckle, Vector3 tip)
        {
            float palm = Vector3.Distance(wrist, knuckle);
            return palm < 0.01f ? 2f : Vector3.Distance(wrist, tip) / palm;
        }

        public static HandGestureState Evaluate(in HandSample s, HandGestureState previous) => Evaluate(s, previous, false);

        /// <param name="nearGrabbable">Hay algo agarrable al lado de la palma: el puño empieza con <see cref="CurlOnNear"/>.</param>
        public static HandGestureState Evaluate(in HandSample s, HandGestureState previous, bool nearGrabbable)
        {
            float limit = previous.Fist ? CurlOff : nearGrabbable ? CurlOnNear : CurlOn;
            bool fist = Extension(s.Wrist, s.IndexKnuckle, s.IndexTip) < limit
                        && Extension(s.Wrist, s.MiddleKnuckle, s.MiddleTip) < limit
                        && Extension(s.Wrist, s.RingKnuckle, s.RingTip) < limit
                        && Extension(s.Wrist, s.LittleKnuckle, s.LittleTip) < limit;
            var next = new HandGestureState { Fist = fist };
            if (fist) return next;

            // Señalar: indice estirado y los otros tres doblados (el pulgar queda libre para el toque).
            float curled = previous.Point ? PointCurlOff : PointCurlOn;
            if (Extension(s.Wrist, s.IndexKnuckle, s.IndexTip) > (previous.Point ? PointOff : PointOn)
                && Extension(s.Wrist, s.MiddleKnuckle, s.MiddleTip) < curled
                && Extension(s.Wrist, s.RingKnuckle, s.RingTip) < curled
                && Extension(s.Wrist, s.LittleKnuckle, s.LittleTip) < curled)
            {
                next.Point = true;
                next.ThumbTap = Vector3.Distance(s.ThumbTip, s.MiddleMid) < (previous.ThumbTap ? TapOff : TapOn);
                return next;
            }

            float index = Vector3.Distance(s.ThumbTip, s.IndexTip);
            float middle = Vector3.Distance(s.ThumbTip, s.MiddleTip);
            // Uno ya empezado manda hasta soltarse; para empezar gana la yema mas cercana al pulgar.
            if (previous.MiddlePinch && middle < PinchOff) next.MiddlePinch = true;
            else if (previous.IndexPinch && index < PinchOff) next.IndexPinch = true;
            else if (middle < PinchOn && middle < index) next.MiddlePinch = true;
            else if (index < PinchOn) next.IndexPinch = true;
            return next;
        }

        /// <summary>Centro de la palma.</summary>
        public static Vector3 Palm(in HandSample s) => (s.Wrist + s.MiddleKnuckle) * 0.5f;

        /// <summary>
        /// Donde va el punto de pinza de una pluma en la mano (manos5): entre las yemas del pulgar y el índice. Con la pinza abierta
        /// (más de <see cref="PenPinchOpen"/>) se acerca al nudillo del índice, así la pluma no queda flotando lejos de los dedos.
        /// </summary>
        public static Vector3 PenPinch(in HandSample s)
        {
            Vector3 tips = (s.ThumbTip + s.IndexTip) * 0.5f;
            float open = Mathf.InverseLerp(PinchOff, PenPinchOpen, Vector3.Distance(s.ThumbTip, s.IndexTip));
            return Vector3.Lerp(tips, (tips + s.IndexKnuckle) * 0.5f, open);
        }

        // ---------------- G7: empujón / tirón con la palma abierta (manos7) ----------------

        /// <summary>Palma abierta: los cuatro dedos estirados más que esto (yema-muñeca / nudillo-muñeca).</summary>
        public const float PushOpen = 1.55f;
        /// <summary>Velocidad (m/s) de la palma para disparar, y por debajo de la que se rearma (histéresis).</summary>
        public const float PushSpeed = 1.2f, PushRearm = 0.4f;
        /// <summary>Coseno mínimo entre la velocidad y la normal de la palma (o su contraria, para el tirón).</summary>
        public const float PushAlign = 0.75f;

        public static bool IsOpenHand(in HandSample s) =>
            Extension(s.Wrist, s.IndexKnuckle, s.IndexTip) > PushOpen && Extension(s.Wrist, s.MiddleKnuckle, s.MiddleTip) > PushOpen
            && Extension(s.Wrist, s.RingKnuckle, s.RingTip) > PushOpen && Extension(s.Wrist, s.LittleKnuckle, s.LittleTip) > PushOpen;

        /// <summary>
        /// Empujón (+1: la mano abierta va hacia donde mira la palma) o tirón (-1: vuelve hacia atrás, con la palma mirando a lo que se
        /// trae). Dispara una vez y se rearma cuando la mano casi se frena (<paramref name="armed"/>). Mismo marco para normal y velocidad.
        /// </summary>
        public static int PalmPush(Vector3 palmNormal, Vector3 velocity, bool open, ref bool armed)
        {
            float speed = velocity.magnitude;
            if (speed < PushRearm) { armed = true; return 0; }
            if (!armed || !open || speed < PushSpeed || palmNormal.sqrMagnitude < 1e-8f) return 0;
            float along = Vector3.Dot(velocity, palmNormal.normalized) / speed;
            if (along > PushAlign) { armed = false; return 1; }
            if (along < -PushAlign) { armed = false; return -1; }
            return 0;
        }

        // ---------------- G9: sacudida con la mano abierta (manos8) ----------------

        /// <summary>Velocidad (m/s) para que un tramo cuente en la sacudida; por debajo de <see cref="ShakeRearm"/> durante <see cref="ShakeQuiet"/> s se rearma.</summary>
        public const float ShakeSpeed = 0.9f, ShakeRearm = 0.35f, ShakeQuiet = 0.25f;
        /// <summary>Cambios de sentido que hacen falta, y el máximo (s) entre tramos rápidos para que sigan siendo la misma sacudida.</summary>
        public const int ShakeTurns = 3;
        public const float ShakeWindow = 0.4f;
        /// <summary>Coseno para contar un cambio de sentido (el tramo nuevo va contra el anterior).</summary>
        public const float ShakeReverse = 0.5f;
        /// <summary>Coseno máximo entre el movimiento y la normal de la palma: la sacudida va de costado (el empujón G7, hacia la palma).</summary>
        public const float ShakeAcross = 0.7f;

        /// <summary>Estado de la sacudida de una mano (<see cref="StepShake"/>).</summary>
        public struct ShakeState
        {
            public Vector3 Axis;
            public int Turns;
            public float LastStrongAt, QuietSince;
            public bool Armed;

            public static ShakeState Initial => new ShakeState { Armed = true, LastStrongAt = -10f, QuietSince = -10f };
        }

        /// <summary>
        /// Sacudida: <see cref="ShakeTurns"/> cambios de sentido rápidos seguidos, con la mano abierta y moviéndola de costado a la palma.
        /// True una vez; se rearma con la mano casi quieta <see cref="ShakeQuiet"/> s (histéresis). Mismo marco para normal y velocidad.
        /// </summary>
        public static bool StepShake(ref ShakeState s, Vector3 velocity, Vector3 palmNormal, bool open, float now)
        {
            float speed = velocity.magnitude;
            if (!s.Armed)
            {
                if (speed >= ShakeRearm) s.QuietSince = now;
                else if (now - s.QuietSince >= ShakeQuiet) s = ShakeState.Initial;
                return false;
            }
            if (s.Axis != Vector3.zero && now - s.LastStrongAt > ShakeWindow) { s.Axis = Vector3.zero; s.Turns = 0; }
            if (!open || speed < ShakeSpeed) return false;
            Vector3 dir = velocity / speed;
            if (palmNormal.sqrMagnitude > 1e-8f && Mathf.Abs(Vector3.Dot(dir, palmNormal.normalized)) > ShakeAcross) return false;
            float d = s.Axis == Vector3.zero ? 1f : Vector3.Dot(dir, s.Axis);
            if (d < -ShakeReverse)
            {
                if (++s.Turns >= ShakeTurns)
                {
                    s = ShakeState.Initial;
                    s.Armed = false;
                    s.QuietSince = now;
                    return true;
                }
                s.Axis = dir;
                s.LastStrongAt = now;
            }
            else if (d > ShakeReverse)
            {
                s.Axis = dir;
                s.LastStrongAt = now;
            }
            return false;
        }

        /// <summary>Abertura (m) pulgar-índice a la que la pluma ya se acercó del todo al nudillo del índice (<see cref="PenPinch"/>).</summary>
        public const float PenPinchOpen = 0.08f;

        /// <summary>
        /// Rotacion de «mando virtual» desde la mano, con la convencion del agarre de OpenXR que usa el juego: adelante = lado del
        /// pulgar (meñique a indice), arriba = hacia la muñeca. Asi la palma queda en -X (derecha) o +X (izquierda).
        /// </summary>
        public static Quaternion GripRotation(in HandSample s)
        {
            Vector3 thumbSide = s.IndexKnuckle - s.LittleKnuckle;
            Vector3 up = s.Wrist - s.MiddleKnuckle;
            if (thumbSide.sqrMagnitude < 1e-8f || up.sqrMagnitude < 1e-8f) return Quaternion.identity;
            return Quaternion.LookRotation(thumbSide, up);
        }

        /// <summary>Normal que sale de la palma.</summary>
        public static Vector3 PalmNormal(in HandSample s, bool right) => GripRotation(s) * (right ? Vector3.left : Vector3.right);

        public static bool IsPalmFacing(in HandSample s, bool right, Vector3 eyes) =>
            Vector3.Dot(PalmNormal(s, right), (eyes - Palm(s)).normalized) > PalmFacing;

        /// <summary>Direccion de apuntado: del hombro estimado al nudillo del indice (estable aunque los dedos se muevan).</summary>
        public static Vector3 AimDirection(Vector3 head, Vector3 headForward, bool right, Vector3 knuckle)
        {
            Vector3 flat = new Vector3(headForward.x, 0f, headForward.z);
            flat = flat.sqrMagnitude < 1e-6f ? Vector3.forward : flat.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 shoulder = head + Vector3.down * 0.18f + side * (right ? 0.16f : -0.16f);
            Vector3 direction = knuckle - shoulder;
            return direction.sqrMagnitude < 1e-6f ? flat : direction.normalized;
        }

        /// <summary>
        /// Desplazamiento de la mano desde donde empezo el pellizco, en el marco del rumbo de la cabeza: x = a los costados,
        /// y = adelante (<paramref name="vertical"/> false) o arriba (true). Con zona muerta y magnitud maxima 1.
        /// </summary>
        public static Vector2 VirtualStick(Vector3 anchor, Vector3 hand, Vector3 headForward, bool vertical)
        {
            Vector3 flat = new Vector3(headForward.x, 0f, headForward.z);
            flat = flat.sqrMagnitude < 1e-6f ? Vector3.forward : flat.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 move = hand - anchor;
            var raw = new Vector2(Vector3.Dot(move, side), vertical ? move.y : Vector3.Dot(move, flat));
            float length = raw.magnitude;
            if (length <= StickDeadZone) return Vector2.zero;
            return raw / length * Mathf.Clamp01((length - StickDeadZone) / (StickRange - StickDeadZone));
        }

        /// <summary>
        /// manos18 (Tamara: «moverse es súper difícil»): caminar con el pellizco tiene más margen que el joystick de girar, porque el rastreo
        /// tiembla al arrastrar. Zona muerta y recorrido (m) del caminar, y desde dónde corre.
        /// </summary>
        public const float WalkDeadZone = 0.03f, WalkRange = 0.12f, WalkRunRange = 0.17f;

        /// <summary>Joystick virtual de caminar (<see cref="WalkDeadZone"/>, <see cref="WalkRange"/>): x = costados, y = adelante.</summary>
        public static Vector2 WalkStick(Vector3 anchor, Vector3 hand, Vector3 headForward)
        {
            Vector3 flat = new Vector3(headForward.x, 0f, headForward.z);
            flat = flat.sqrMagnitude < 1e-6f ? Vector3.forward : flat.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 move = hand - anchor;
            var raw = new Vector2(Vector3.Dot(move, side), Vector3.Dot(move, flat));
            float length = raw.magnitude;
            if (length <= WalkDeadZone) return Vector2.zero;
            return raw / length * Mathf.Clamp01((length - WalkDeadZone) / (WalkRange - WalkDeadZone));
        }

        /// <summary>Caminando: true si la mano se alejó en horizontal más de <see cref="WalkRunRange"/> del ancla (correr).</summary>
        public static bool WalkRun(Vector3 anchor, Vector3 hand) =>
            new Vector2(hand.x - anchor.x, hand.z - anchor.z).sqrMagnitude > WalkRunRange * WalkRunRange;

        /// <summary>Pulgar arriba (manos18, girar): pulgar a más de esto (m) del nudillo del índice para empezar / para seguir.</summary>
        public const float ThumbOutOn = 0.065f, ThumbOutOff = 0.05f;
        /// <summary>Y apuntando hacia arriba: componente vertical mínima de la dirección del pulgar (ejes del rig).</summary>
        public const float ThumbUpOn = 0.7f, ThumbUpOff = 0.5f;

        /// <summary>
        /// Pulgar arriba: mano cerrada (<paramref name="fist"/>) con el pulgar estirado hacia arriba. El giro es este gesto más un golpe de
        /// muñeca al costado (reemplaza al pellizco del dedo mayor en el cartel).
        /// </summary>
        public static bool IsThumbUp(in HandSample s, bool fist, bool previous)
        {
            if (!fist) return false;
            Vector3 fistCenter = (s.IndexKnuckle + s.LittleKnuckle) * 0.5f;
            Vector3 thumb = s.ThumbTip - fistCenter;
            if (thumb.sqrMagnitude < 1e-6f) return false;
            float up = thumb.normalized.y;
            float out_ = Vector3.Distance(s.ThumbTip, s.IndexKnuckle);
            return out_ > (previous ? ThumbOutOff : ThumbOutOn) && up > (previous ? ThumbUpOff : ThumbUpOn);
        }

        /// <summary>Caminar arrastrando el pellizco: true si la mano se alejó en horizontal más de <see cref="RunRange"/> del ancla (correr).</summary>
        public static bool StickRun(Vector3 anchor, Vector3 hand) =>
            new Vector2(hand.x - anchor.x, hand.z - anchor.z).sqrMagnitude > RunRange * RunRange;

        // ---------------- Gestos de dos manos (opción B, Tamara 2026-12-07) ----------------

        /// <summary>Toque en el dorso: altura (m) sobre el eje muñeca-nudillos hacia el dorso para empezar (min, max) y para seguir (max).</summary>
        public const float BackMinHeight = -0.005f, BackOnHeight = 0.045f, BackOffHeight = 0.06f;
        /// <summary>Toque en el dorso: distancia (m) máxima al costado del eje de la mano para empezar / seguir.</summary>
        public const float BackOnSide = 0.04f, BackOffSide = 0.055f;
        /// <summary>Palmas juntas: distancia (m) entre centros y coseno entre normales (opuestas) para empezar / seguir.</summary>
        public const float JoinOnDistance = 0.065f, JoinOffDistance = 0.09f, JoinOnFacing = -0.6f, JoinOffFacing = -0.4f;
        /// <summary>«Abrir el libro»: juntas al menos JoinMinSeconds y, en OpenSeconds de separarlas, a más de OpenDistance (m).</summary>
        public const float JoinMinSeconds = 0.1f, OpenSeconds = 0.8f, OpenDistance = 0.18f;
        /// <summary>Marco: yema del índice contra la del pulgar de la otra mano (m, empezar / seguir); palmas separadas al menos FrameMinPalms.</summary>
        public const float FrameOn = 0.035f, FrameOff = 0.06f, FrameMinPalms = 0.08f, FrameCooldown = 0.5f;
        /// <summary>Toque y mantener en el dorso, como los botones del mando: B toque &lt; TapSeconds; A y B mantener ≥ HoldSeconds.</summary>
        public const float TouchTapSeconds = 0.4f, TouchHoldSeconds = 0.6f;

        /// <summary>
        /// Dónde toca <paramref name="tip"/> el DORSO de la mano <paramref name="target"/>: <see cref="BackZone.Wrist"/> (muñeca y
        /// principio del antebrazo) o <see cref="BackZone.Hand"/> (dorso de la mano, hasta los nudillos). Del lado de la palma no
        /// cuenta (ahí están la barra y los botones de la muñeca). Con histéresis y un hueco entre zonas para no saltar de una a otra.
        /// </summary>
        public static BackZone BackTouch(in HandSample target, bool targetRight, Vector3 tip, BackZone previous)
        {
            Vector3 axis = target.MiddleKnuckle - target.Wrist;
            float length = axis.magnitude;
            if (length < 0.02f) return BackZone.None;
            axis /= length;
            Vector3 back = -PalmNormal(target, targetRight);
            Vector3 d = tip - target.Wrist;
            float alongMeters = Vector3.Dot(d, axis);
            float height = Vector3.Dot(d, back);
            float side = (d - axis * alongMeters - back * height).magnitude;
            bool held = previous != BackZone.None;
            if (height < BackMinHeight || height > (held ? BackOffHeight : BackOnHeight) || side > (held ? BackOffSide : BackOnSide))
                return BackZone.None;
            float along = alongMeters / length; // 0 = muñeca, 1 = nudillos
            if (previous == BackZone.Wrist && along > -0.9f && along < 0.35f) return BackZone.Wrist;
            if (previous == BackZone.Hand && along > 0.25f && along < 1.15f) return BackZone.Hand;
            if (along > -0.7f && along < 0.2f) return BackZone.Wrist;
            if (along > 0.4f && along < 1.05f) return BackZone.Hand;
            return BackZone.None;
        }

        /// <summary>Índice estirado (para tocar con la yema; con la mano cerrada no cuenta).</summary>
        public static bool IndexOut(in HandSample s) => Extension(s.Wrist, s.IndexKnuckle, s.IndexTip) > PointOff;

        /// <summary>Palmas juntas, una contra la otra (como para aplaudir o rezar).</summary>
        public static bool PalmsJoined(in HandSample left, in HandSample right, bool previous)
        {
            float distance = Vector3.Distance(Palm(left), Palm(right));
            float facing = Vector3.Dot(PalmNormal(left, false), PalmNormal(right, true));
            return distance < (previous ? JoinOffDistance : JoinOnDistance) && facing < (previous ? JoinOffFacing : JoinOnFacing);
        }

        /// <summary>
        /// Marco de foto con las dos manos: yema del índice izquierdo contra la del pulgar derecho y la del índice derecho contra la del
        /// pulgar izquierdo, con los índices estirados y las palmas separadas.
        /// </summary>
        public static bool IsFrame(in HandSample left, in HandSample right, bool previous)
        {
            float on = previous ? FrameOff : FrameOn;
            return Vector3.Distance(left.IndexTip, right.ThumbTip) < on && Vector3.Distance(right.IndexTip, left.ThumbTip) < on
                   && Vector3.Distance(Palm(left), Palm(right)) > FrameMinPalms && IndexOut(left) && IndexOut(right);
        }

        /// <summary>
        /// Un cuadro de los gestos de dos manos (espacio de rastreo). Igual que los botones de cada mando: en la mano derecha, el dorso
        /// de la muñeca = A (toque: recargar; mantener: cambiar tinta) y el dorso de la mano = B (toque: siguiente herramienta o modo
        /// fijo del grimorio; mantener: arrojar), tocados con el índice izquierdo. En la izquierda, el dorso de la muñeca = X
        /// (deshacer), tocado con el índice derecho. Juntar y separar las palmas = grimorio; el marco = vista de frente.
        /// Sin rastreo de alguna mano, todo se cancela sin disparar. Sin allocations.
        /// </summary>
        public static HandEvent StepTwoHands(in HandSample left, bool leftTracked, in HandSample right, bool rightTracked,
                                             ref TwoHandState state, float now)
        {
            if (!leftTracked || !rightTracked)
            {
                state.LeftOnRight = state.RightOnLeft = BackZone.None;
                state.Joined = state.Frame = false;
                state.OpenFrom = -10f;
                return HandEvent.None;
            }
            HandEvent events = HandEvent.None;

            bool frame = IsFrame(left, right, state.Frame);
            if (frame && !state.Frame && now - state.FrameAt >= FrameCooldown) { events |= HandEvent.Frame; state.FrameAt = now; }
            state.Frame = frame;

            bool joined = !frame && PalmsJoined(left, right, state.Joined);
            if (joined && !state.Joined) state.JoinedSince = now;
            if (!joined && state.Joined) state.OpenFrom = now - state.JoinedSince >= JoinMinSeconds ? now : -10f;
            state.Joined = joined;
            if (!joined && state.OpenFrom >= 0f)
            {
                if (now - state.OpenFrom > OpenSeconds) state.OpenFrom = -10f;
                else if (Vector3.Distance(Palm(left), Palm(right)) > OpenDistance) { events |= HandEvent.Grimoire; state.OpenFrom = -10f; }
            }

            bool free = !frame && !joined;
            BackZone onLeft = free && IndexOut(right) ? BackTouch(left, false, right.IndexTip, state.RightOnLeft) : BackZone.None;
            if (onLeft == BackZone.Wrist && state.RightOnLeft != BackZone.Wrist) events |= HandEvent.Undo;
            state.RightOnLeft = onLeft;

            BackZone onRight = free && IndexOut(left) ? BackTouch(right, true, left.IndexTip, state.LeftOnRight) : BackZone.None;
            if (onRight != state.LeftOnRight)
            {
                if (state.LeftOnRight != BackZone.None && !state.HoldDone)
                {
                    float heldFor = now - state.TouchSince;
                    if (state.LeftOnRight == BackZone.Wrist) events |= HandEvent.Reload;
                    else if (heldFor < TouchTapSeconds) events |= HandEvent.NextOrPin;
                }
                state.TouchSince = now;
                state.HoldDone = false;
            }
            else if (onRight != BackZone.None && !state.HoldDone && now - state.TouchSince >= TouchHoldSeconds)
            {
                events |= onRight == BackZone.Wrist ? HandEvent.InkCycle : HandEvent.Throw;
                state.HoldDone = true;
            }
            state.LeftOnRight = onRight;
            return events;
        }
    }

    /// <summary>Zona del dorso que toca la yema de la otra mano.</summary>
    public enum BackZone { None, Wrist, Hand }

    /// <summary>Lo que dispararon los gestos de dos manos en un cuadro (puede haber más de uno).</summary>
    [System.Flags]
    public enum HandEvent
    {
        None = 0, Undo = 1, NextOrPin = 2, Throw = 4, Reload = 8, InkCycle = 16, Grimoire = 32, Frame = 64,
    }

    /// <summary>Estado de los gestos de dos manos entre cuadros (<see cref="HandGestureMath.StepTwoHands"/>).</summary>
    public struct TwoHandState
    {
        /// <summary>Dónde toca el índice izquierdo la mano derecha, y el derecho la izquierda.</summary>
        public BackZone LeftOnRight, RightOnLeft;
        public float TouchSince;
        public bool HoldDone;
        public bool Joined, Frame;
        public float JoinedSince, OpenFrom, FrameAt;

        public static TwoHandState Initial => new TwoHandState { OpenFrom = -10f, FrameAt = -10f };
    }
}
