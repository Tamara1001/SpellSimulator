using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Chequeo del smoke para las manos del Quest (KI-159) con una fuente falsa: arma un <see cref="VrHandInput"/> suelto (sin
    /// jugador ni subsistema XR, no cambia de modo) y le pasa poses sintéticas. Verifica pellizco = gatillo, puño = agarre que no
    /// se suelta al perder el rastreo, joystick virtual (zona muerta y adelante), menú con la palma izquierda a la cara y que el
    /// «mando virtual» quede en la palma. Devuelve null si pasa o el motivo del fallo.
    /// </summary>
    public static class HarnessVrHands
    {
        // Mano derecha abierta, palma hacia abajo, dedos hacia +Z, pulgar hacia -X (igual que HandGestureTests).
        private static HandSample Open(bool right)
        {
            float m = right ? 1f : -1f;
            return new HandSample
            {
                Wrist = Vector3.zero,
                IndexKnuckle = new Vector3(-0.025f * m, 0f, 0.09f), MiddleKnuckle = new Vector3(0f, 0f, 0.09f),
                RingKnuckle = new Vector3(0.02f * m, 0f, 0.085f), LittleKnuckle = new Vector3(0.04f * m, 0f, 0.075f),
                ThumbTip = new Vector3(-0.09f * m, 0f, 0.07f), IndexTip = new Vector3(-0.03f * m, 0f, 0.18f),
                MiddleTip = new Vector3(0f, 0f, 0.19f), RingTip = new Vector3(0.025f * m, 0f, 0.175f),
                LittleTip = new Vector3(0.055f * m, 0f, 0.145f),
            };
        }

        private static HandSample Fist(bool right)
        {
            float m = right ? 1f : -1f;
            HandSample s = Open(right);
            s.IndexTip = new Vector3(-0.025f * m, -0.02f, 0.07f);
            s.MiddleTip = new Vector3(0f, -0.02f, 0.065f);
            s.RingTip = new Vector3(0.02f * m, -0.02f, 0.06f);
            s.LittleTip = new Vector3(0.035f * m, -0.02f, 0.055f);
            s.ThumbTip = new Vector3(-0.025f * m, -0.02f, 0.075f);
            return s;
        }

        private static HandSample Moved(HandSample s, Vector3 d)
        {
            s.Wrist += d; s.ThumbTip += d; s.IndexTip += d; s.MiddleTip += d; s.RingTip += d; s.LittleTip += d;
            s.IndexKnuckle += d; s.MiddleKnuckle += d; s.RingKnuckle += d; s.LittleKnuckle += d; s.MiddleMid += d;
            return s;
        }

        /// <summary>Arco del teletransporte: piso libre = vale; pared o piso ocupado = no vale.</summary>
        private static string CheckTeleportTrace(Transform parent)
        {
            var points = new Vector3[VrHandTeleport.MaxPoints];
            var hits = new RaycastHit[8];
            var overlap = new Collider[8];
            Vector3 origin = new Vector3(0f, 1501.4f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(parent, false);
            floor.transform.SetPositionAndRotation(new Vector3(0f, 1500f - 0.05f, 4f), Quaternion.identity);
            floor.transform.localScale = new Vector3(6f, 0.1f, 10f);
            Physics.SyncTransforms();
            Vector3 dir = new Vector3(0f, -0.25f, 1f).normalized;
            if (!VrHandTeleport.Trace(origin, dir, null, 1.7f, points, hits, overlap, out int n, out Vector3 target))
                return "teletransporte: piso libre no vale";
            if (n < 3 || target.z < 0.5f || Mathf.Abs(target.y - 1500f) > 0.02f) return $"teletransporte: el arco cae mal ({target}, {n} puntos)";

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(target + Vector3.up * 0.9f, Quaternion.identity);
            box.transform.localScale = new Vector3(0.3f, 0.6f, 0.3f);
            Physics.SyncTransforms();
            if (VrHandTeleport.Trace(origin, dir, null, 1.7f, points, hits, overlap, out _, out Vector3 blocked) && Vector3.Distance(blocked, target) < 0.05f)
                return "teletransporte: deja aparecer dentro de un objeto";
            box.transform.localScale = new Vector3(0.5f, 3f, 0.1f);
            box.transform.SetPositionAndRotation(origin + new Vector3(0f, -0.5f, 1.2f), Quaternion.identity);
            Physics.SyncTransforms();
            if (VrHandTeleport.Trace(origin, dir, null, 1.7f, points, hits, overlap, out _, out _))
                return "teletransporte: vale contra una pared";
            return null;
        }

        public static string Run()
        {
            var root = new GameObject("SmokeVrHands");
            try
            {
                Transform rig = new GameObject("Rig").transform;
                rig.SetParent(root.transform, false);
                Transform left = new GameObject("L").transform, right = new GameObject("R").transform;
                left.SetParent(rig, false);
                right.SetParent(rig, false);
                var hands = root.AddComponent<VrHandInput>();
                hands.InitProbe(left, right);

                // Cabeza 0,5 m arriba de la mano, mirando hacia +Z.
                Vector3 head = new Vector3(0f, 0.5f, -0.1f), forward = Vector3.forward;
                VrHandInput.Hand r = hands.Get(true), l = hands.Get(false);

                hands.Feed(true, Open(true), true, head, forward);
                if (r.Trigger > 0f || r.Grip || r.StickActive) return "mano abierta hace algo";
                if (Vector3.Distance(right.localPosition, HandGestureMath.Palm(Open(true))) > 0.001f) return "el mando virtual no queda en la palma";

                HandSample pinch = Open(true);
                pinch.ThumbTip = pinch.IndexTip + new Vector3(-0.01f, 0f, 0f);
                hands.Feed(true, pinch, true, head, forward);
                if (r.Trigger < 1f || r.Grip) return "pellizco del índice no da gatillo";
                hands.Feed(true, Open(true), true, head, forward);
                if (r.Trigger > 0f) return "el gatillo no se suelta al abrir";

                hands.Feed(true, Fist(true), true, head, forward);
                if (!r.Grip) return "puño no agarra";
                hands.Feed(true, default, false, head, forward);
                if (!r.Grip || r.Tracked) return "perder el rastreo soltó lo agarrado";
                hands.Feed(true, Open(true), true, head, forward);
                if (r.Grip) return "abrir la mano no suelta";

                // Joystick de aire (KI-174): mano libre (izquierda), pellizco del indice en el aire y 6 cm adelante = caminar.
                HandSample walk = Open(false);
                walk.ThumbTip = walk.IndexTip + new Vector3(0.01f, 0f, 0f);
                hands.Feed(false, walk, true, head, forward);
                if (!l.StickActive || l.Stick.sqrMagnitude > 0f || l.Trigger > 0f) return "pellizco en el aire de la mano libre no ancla el joystick (o usa)";
                // manos18: caminar tiene 3 cm de zona muerta y 12 de recorrido (9 cm adelante = 2/3 del stick).
                hands.Feed(false, Moved(walk, new Vector3(0f, 0f, 0.09f)), true, head, forward);
                if (l.Stick.y < 0.4f || Mathf.Abs(l.Stick.x) > 0.1f) return $"joystick de aire adelante da {l.Stick}";
                hands.Feed(false, default, false, head, forward);
                if (l.StickActive || l.Stick.sqrMagnitude > 0f) return "perder el rastreo deja caminando";
                hands.Feed(false, Open(false), true, head, forward);
                if (l.StickActive) return "abrir la mano deja caminando";

                // El pellizco del mayor ya no camina con la mano libre; con la principal sigue siendo girar.
                HandSample mid = Open(false);
                mid.ThumbTip = mid.MiddleTip + new Vector3(0.008f, 0f, 0f);
                hands.Feed(false, mid, true, head, forward);
                if (l.StickActive) return "el pellizco del mayor izquierdo sigue caminando";
                hands.Feed(false, Open(false), true, head, forward);
                HandSample turn = Open(true);
                turn.ThumbTip = turn.MiddleTip + new Vector3(-0.008f, 0f, 0f);
                hands.Feed(true, turn, true, head, forward);
                hands.Feed(true, Moved(turn, new Vector3(0.07f, 0f, 0f)), true, head, forward);
                if (!r.StickActive || r.Stick.x < 0.4f) return $"pellizco del mayor derecho no gira ({r.Stick})";
                hands.Feed(true, Open(true), true, head, forward);

                // manos18: pulgar arriba con la mano principal y golpe al costado = girar, sin agarrar.
                HandSample thumbUp = Fist(true);
                thumbUp.ThumbTip = new Vector3(0.0f, 0.09f, 0.075f);
                hands.Feed(true, thumbUp, true, head, forward);
                if (!r.ThumbUp || r.Grip) return "el pulgar arriba no se reconoce (o agarra)";
                hands.Feed(true, Moved(thumbUp, new Vector3(0.07f, 0f, 0f)), true, head, forward);
                if (!r.StickActive || r.Stick.x < 0.4f) return $"pulgar arriba y golpe al costado no gira ({r.Stick})";
                hands.Feed(true, Open(true), true, head, forward);
                if (r.StickActive || r.ThumbUp) return "abrir la mano deja el giro";

                // Señalar con la mano libre (teletransporte) y tocar el costado del mayor con el pulgar.
                HandSample point = Fist(false);
                point.IndexTip = Open(false).IndexTip;
                point.MiddleMid = new Vector3(0.002f, -0.03f, 0.075f);
                point.ThumbTip = new Vector3(0.05f, 0.02f, 0.06f);
                hands.Feed(false, point, true, head, forward);
                if (!l.Gesture.Point || l.Gesture.ThumbTap || l.StickActive || l.Grip) return "señalar no se reconoce (o camina / agarra)";
                point.ThumbTip = point.MiddleMid + new Vector3(-0.012f, 0f, 0f);
                hands.Feed(false, point, true, head, forward);
                if (!l.Gesture.Point || !l.Gesture.ThumbTap) return "el toque del pulgar al mayor no confirma";
                hands.Feed(false, Open(false), true, head, forward);
                string teleport = CheckTeleportTrace(root.transform);
                if (teleport != null) return teleport;

                // Menú: palma izquierda hacia la cara (palma arriba con la cabeza encima) + pellizco.
                HandSample up = Open(false);
                Quaternion flip = Quaternion.AngleAxis(180f, Vector3.forward);
                up.ThumbTip = flip * up.ThumbTip; up.IndexTip = flip * up.IndexTip; up.MiddleTip = flip * up.MiddleTip;
                up.RingTip = flip * up.RingTip; up.LittleTip = flip * up.LittleTip; up.IndexKnuckle = flip * up.IndexKnuckle;
                up.MiddleKnuckle = flip * up.MiddleKnuckle; up.RingKnuckle = flip * up.RingKnuckle; up.LittleKnuckle = flip * up.LittleKnuckle;
                if (!HandGestureMath.IsPalmFacing(up, false, head)) return "la pose de prueba del menú no mira a la cara";
                hands.Feed(false, up, true, head, forward);
                if (hands.ConsumeMenu()) return "palma a la cara sin pellizco abre el menú";
                up.ThumbTip = up.IndexTip + new Vector3(0.01f, 0f, 0f);
                hands.Feed(false, up, true, head, forward);
                if (!hands.ConsumeMenu() || l.Trigger > 0f) return "palma izquierda a la cara + pellizco no abre el menú (o usa)";
                hands.Feed(false, up, true, head, forward);
                if (hands.ConsumeMenu()) return "mantener el pellizco vuelve a abrir el menú";
                return null;
            }
            finally
            {
                Object.Destroy(root);
            }
        }
    }
}
