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

        public static HandGestureState Evaluate(in HandSample s, HandGestureState previous)
        {
            float limit = previous.Fist ? CurlOff : CurlOn;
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

        /// <summary>Caminar arrastrando el pellizco: true si la mano se alejó en horizontal más de <see cref="RunRange"/> del ancla (correr).</summary>
        public static bool StickRun(Vector3 anchor, Vector3 hand) =>
            new Vector2(hand.x - anchor.x, hand.z - anchor.z).sqrMagnitude > RunRange * RunRange;
    }
}
