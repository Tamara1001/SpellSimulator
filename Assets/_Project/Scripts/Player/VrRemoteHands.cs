using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Manitos de un jugador remoto en VR (lo que ven los demás): el mismo modelo que las manos locales, recortado igual
    /// (<see cref="VrFloatingHands"/>), con la muñeca y el cierre de cada dedo que llegan por red. Sin IK: se copia la pose.
    /// Va colgado de la raíz del avatar de red; las poses llegan en el espacio local de esa raíz.
    /// </summary>
    public sealed class VrRemoteHands : MonoBehaviour
    {
        private const float FollowRate = 18f;
        private const float CurlSpeed = 8f;

        private sealed class Hand
        {
            internal readonly VrGripPose Grip = new VrGripPose();
            internal Transform Wrist;
            internal Vector3 TargetPosition;
            internal Quaternion TargetRotation = Quaternion.identity;
            internal readonly float[] TargetCurls = new float[VrGripPose.DigitCount];
            internal readonly float[] Curls = new float[VrGripPose.DigitCount];
            internal bool Valid;
            internal bool Placed;
        }

        private readonly Hand left = new Hand();
        private readonly Hand right = new Hand();
        private Renderer[] renderers;
        private Renderer skin;
        private Transform[] cuffs;

        /// <summary>
        /// [Red, manos13] Piel y mangas con el aspecto del vestidor de ESTE jugador remoto (orden de <see cref="AvatarOption"/>,
        /// como lo desempaqueta <c>NetAvatarLook</c>).
        /// </summary>
        public void ApplyLook(int[] look)
        {
            if (look == null || look.Length <= (int)AvatarOption.Skin) return;
            VrFloatingHands.TintLook(skin, cuffs, look[(int)AvatarOption.Skin], look[(int)AvatarOption.Tunic]);
            World.MirrorSubjects.Touch();
        }
        private bool visible = true;
        // LOD (opt-faseB-red): cada cuántos cuadros se posan y si se animan los dedos (lo decide Net.NetPlayer con RemoteLodMath).
        private int lodInterval = 1, lodStagger;
        private bool lodFingers = true;
        private float pendingDt;
        // opt-faseB-red2: la pose ya llega interpolada por el búfer de NetPlayer; sin este suavizado extra la mano no va ~55 ms atrás de la cabeza.
        private bool smoothing = true;

        /// <summary>False si los objetivos ya vienen interpolados (búfer de red): la muñeca va directo al objetivo. Los dedos siguen con su tope de velocidad.</summary>
        public void SetSmoothing(bool on) => smoothing = on;

        /// <summary>LOD del remoto: se posan cada <paramref name="interval"/> cuadros (desfasados por <paramref name="stagger"/>) y, sin
        /// <paramref name="fingers"/>, los dedos quedan en su última pose.</summary>
        public void SetLod(int interval, bool fingers, int stagger)
        {
            lodInterval = Mathf.Max(1, interval);
            lodFingers = fingers;
            lodStagger = stagger;
        }

        /// <summary>True si se ve alguna de las dos manos (el jugador remoto está en VR).</summary>
        public bool Visible => visible;

        /// <summary>Monta las manitos bajo <paramref name="avatarRoot"/>. Null si falta el modelo o no se pudo recortar.</summary>
        public static VrRemoteHands Mount(Transform avatarRoot)
        {
            GameObject asset = Resources.Load<GameObject>(VrArmsRig.ModelResource);
            if (asset == null || !VrGripBake.Available) return null;
            GameObject model = Instantiate(asset, avatarRoot, false);
            model.name = "ManosRemotas";
            VrRemoteHands hands = model.AddComponent<VrRemoteHands>();
            if (hands.Bind())
            {
                // avatar23: el espejo también refleja las manitos (el cuerpo remoto esconde las suyas cuando se ven estas).
                World.MirrorSubjects.Register(model.transform);
                return hands;
            }
            model.SetActive(false);
            Destroy(model);
            return null;
        }

        private bool Bind()
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null) return false;
            if (TryGetComponent(out Animator animator)) animator.enabled = false;
            if (!VrGripBake.Apply(bones, false)) return false;
            if (!left.Grip.Bind(bones, "L") || !right.Grip.Bind(bones, "R")) return false;
            if (!bones.TryGetValue("hand.L", out left.Wrist) || !bones.TryGetValue("hand.R", out right.Wrist)) return false;
            left.Grip.Capture(false);
            right.Grip.Capture(false);
            VrGripBake.Apply(bones, true);
            left.Grip.Capture(true);
            right.Grip.Capture(true);
            VrGripBake.Apply(bones, false);
            cuffs = VrFloatingHands.Apply(skin, bones, -1);
            if (cuffs == null) return false;
            this.skin = skin;

            skin.localBounds = new Bounds(skin.localBounds.center, Vector3.one * 4f);
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.updateWhenOffscreen = false;
            Material material = VrArmsRig.SkinMaterial();
            if (material != null) skin.sharedMaterial = material;
            renderers = GetComponentsInChildren<Renderer>(true);
            // Hasta que llegue su aspecto: piel por defecto y la túnica de fábrica (manos13).
            VrFloatingHands.TintLook(skin, cuffs, AvatarAppearance.DefaultSkin, 0);
            SetVisible(false);
            return true;
        }

        /// <summary>Pose que llegó por red (espacio local de la raíz del avatar). valid = false oculta esa mano.</summary>
        public void SetTarget(bool isRight, bool valid, Vector3 localPosition, Quaternion localRotation, float[] curls)
        {
            Hand hand = isRight ? right : left;
            hand.Valid = valid;
            if (!valid) { hand.Placed = false; return; }
            hand.TargetPosition = localPosition;
            hand.TargetRotation = localRotation;
            for (int digit = 0; digit < VrGripPose.DigitCount; digit++) hand.TargetCurls[digit] = curls[digit];
        }

        private void LateUpdate()
        {
            bool show = left.Valid || right.Valid;
            if (show != visible) SetVisible(show);
            if (!show) { pendingDt = 0f; return; }
            pendingDt += Time.deltaTime;
            if (!RemoteLodMath.Due(Time.frameCount, lodInterval, lodStagger)) return;
            Transform root = transform.parent != null ? transform.parent : transform;
            float dt = pendingDt;
            pendingDt = 0f;
            float k = smoothing ? 1f - Mathf.Exp(-FollowRate * dt) : 1f;
            Follow(left, root, k, dt, lodFingers);
            Follow(right, root, k, dt, lodFingers);
        }

        /// <summary>[Tests / harness] Aplica ya la última pose recibida, sin suavizado.</summary>
        public void ApplyNow()
        {
            left.Placed = false;
            right.Placed = false;
            bool show = left.Valid || right.Valid;
            if (show != visible) SetVisible(show);
            Transform root = transform.parent != null ? transform.parent : transform;
            Follow(left, root, 1f, 0f, true);
            Follow(right, root, 1f, 0f, true);
        }

        /// <summary>[Tests / harness] Muñeca y yema del índice de una mano, en mundo.</summary>
        public void Probe(bool isRight, out Vector3 wrist, out Vector3 indexTip)
        {
            Hand hand = isRight ? right : left;
            wrist = hand.Wrist.position;
            indexTip = hand.Grip.Joint(1, VrGripPose.SegmentCount).position;
        }

        private static void Follow(Hand hand, Transform root, float k, float dt, bool fingers)
        {
            if (!hand.Valid) return;
            Vector3 position = root.TransformPoint(hand.TargetPosition);
            Quaternion rotation = root.rotation * hand.TargetRotation;
            if (hand.Placed)
            {
                position = Vector3.Lerp(hand.Wrist.position, position, k);
                rotation = Quaternion.Slerp(hand.Wrist.rotation, rotation, k);
            }
            hand.Wrist.SetPositionAndRotation(position, rotation);
            if (fingers || !hand.Placed) // LOD lejos: los dedos quedan como estaban (son el grueso del costo: ~15 huesos por mano)
            {
                for (int digit = 0; digit < VrGripPose.DigitCount; digit++)
                {
                    hand.Curls[digit] = hand.Placed ? Mathf.MoveTowards(hand.Curls[digit], hand.TargetCurls[digit], CurlSpeed * dt) : hand.TargetCurls[digit];
                    hand.Grip.SetCurl(digit, hand.Curls[digit]);
                }
            }
            hand.Placed = true;
        }

        private void SetVisible(bool on)
        {
            visible = on;
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].enabled = on;
        }
    }
}
