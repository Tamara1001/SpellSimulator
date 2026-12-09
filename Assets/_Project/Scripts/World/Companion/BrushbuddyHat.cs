using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Sombrerito del Brushbuddy: copia del sombrero del avatar del jugador (nodo «Hat» del modelo del vestidor) apoyada en la cabeza del
    /// gusano, con el color de la ropa. Lo tiñe el mismo <see cref="AvatarAppearance"/> que al jugador: copa y forro con el color de la capa,
    /// la cinta sin cambios. Se arma con <see cref="BrushbuddySpawner.Spawned"/> (contrato con multiplayer4). El gusano propio sigue al perfil
    /// del vestidor; al de otro jugador (puppet) la red le pasa el aspecto del dueño por <see cref="IBuddyLook.ApplyLook"/>: es el mismo
    /// avatarLook que NetPlayer ya sincroniza (NetAvatarLook), así que no viaja nada nuevo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BrushbuddyHat : MonoBehaviour, IBuddyLook
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            BrushbuddySpawner.Spawned -= OnSpawned;
            BrushbuddySpawner.Spawned += OnSpawned;
        }

        private static void OnSpawned(GameObject buddyRoot, bool puppet)
        {
            if (buddyRoot == null) return;
            BrushbuddyHat hat = Attach(buddyRoot, buddyRoot.transform);
            if (hat != null) hat.remote = puppet;   // el puppet espera ApplyLook del dueño; mientras tanto, el color de fábrica
            if (hat != null && puppet) hat.appearance.ApplyLook(new int[6]);
        }

        public const string HatNode = "Hat";
        private const string HeadBone = "Head", HeadAnchor = "HeadAnchor";

        private AvatarAppearance appearance;
        private bool remote;
        // Parado (brushbuddy22): el gorrito se corre a la punta de la cabeza y se inclina adelante, con la transición del rig.
        private BrushbuddyRig rig;
        private Vector3 restPos, forwardLocal, rightLocal;
        private Quaternion restRot;
        private float lastStand = -1f;

        /// <summary>El sombrero armado (null si el modelo del avatar no tiene uno).</summary>
        public Transform Hat { get; private set; }

        /// <summary>
        /// Arma el sombrero sobre el gusano recién creado (pose de reposo) y devuelve el componente, o null si falta el avatar del jugador,
        /// su sombrero o el hueso Head del gusano. Lo llama <see cref="OnSpawned"/> (gusano en el origen, en pose de reposo).
        /// </summary>
        public static BrushbuddyHat Attach(GameObject buddyRoot, Transform visual)
        {
            if (buddyRoot == null || visual == null) return null;
            if (buddyRoot.TryGetComponent(out BrushbuddyHat existing)) return existing;   // una sola vez por gusano
            Transform head = Find(visual, HeadBone);
            PlayerAvatar avatar = FindFirstObjectByType<PlayerAvatar>(FindObjectsInactive.Include);
            GameObject model = avatar != null ? avatar.ModelAsset : null;
            if (head == null || model == null) { Debug.LogWarning("[Brushbuddy] Sin sombrero: falta el hueso Head o el avatar del jugador."); return null; }

            MeshRenderer source = null;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                if (PlayerAvatar.RigNodeName(renderer.name) == HatNode) { source = renderer; break; }
            Transform avatarHead = Find(model.transform, HeadBone), anchor = Find(model.transform, HeadAnchor);
            if (source == null || !source.TryGetComponent(out MeshFilter sourceFilter) || sourceFilter.sharedMesh == null)
            {
                Debug.LogWarning("[Brushbuddy] Sin sombrero: el modelo del avatar no trae el nodo Hat.");
                return null;
            }

            // Espacio del avatar: el del asset (en CreateRemote la copia solo gira alrededor de Y), con el frente cabeza → HeadAnchor.
            Vector3 avatarForward = avatarHead != null && anchor != null ? anchor.position - avatarHead.position : Vector3.forward;
            Quaternion hatInAvatar = source.transform.rotation;
            Quaternion toBuddy = BrushbuddyHatMath.AvatarToBuddy(buddyRoot.transform.rotation, avatarForward);
            Vector3 baseCenter = BrushbuddyHatMath.BaseCenter(sourceFilter.sharedMesh.bounds, hatInAvatar, out float width);
            float scale = BrushbuddyHatMath.Scale(width);

            var hat = new GameObject(HatNode);
            hat.layer = head.gameObject.layer;
            hat.AddComponent<MeshFilter>().sharedMesh = sourceFilter.sharedMesh;
            var hatRenderer = hat.AddComponent<MeshRenderer>();
            hatRenderer.sharedMaterials = source.sharedMaterials;
            hat.transform.SetPositionAndRotation(
                BrushbuddyHatMath.Position(BrushbuddyHatMath.HeadTop(head.position, buddyRoot.transform.rotation), toBuddy, baseCenter, scale),
                toBuddy * hatInAvatar);
            hat.transform.localScale = Vector3.one * scale;
            hat.transform.SetParent(head, true);   // sigue a la cabeza (giros, saltos, susto)

            var component = buddyRoot.AddComponent<BrushbuddyHat>();
            component.Hat = hat.transform;
            component.restPos = hat.transform.localPosition;
            component.restRot = hat.transform.localRotation;
            component.forwardLocal = head.InverseTransformVector(buddyRoot.transform.forward);    // 1 m hacia la cara, en el espacio de la cabeza
            component.rightLocal = head.InverseTransformDirection(buddyRoot.transform.right);
            component.appearance = new AvatarAppearance(hat.transform, null);
            component.appearance.Apply();
            AvatarAppearance.Changed += component.OnLocalChanged;
            return component;
        }

        /// <summary>
        /// Aspecto del dueño (las 6 opciones de <see cref="AvatarAppearance.LocalLook"/>, como llegan por red; IBuddyLook). Null vuelve al perfil local.
        /// </summary>
        public void ApplyLook(int[] look)
        {
            if (appearance == null) return;
            remote = look != null;
            appearance.ApplyLook(look);
        }

        private void OnLocalChanged()
        {
            if (!remote && appearance != null) appearance.Apply();
        }

        private void LateUpdate()
        {
            if (Hat == null) return;
            if (rig == null && !TryGetComponent(out rig)) return;
            float w = rig.Stand;
            if (Mathf.Abs(w - lastStand) < 1e-4f) return;
            lastStand = w;
            Hat.localPosition = restPos + forwardLocal * (BrushbuddyPoseMath.HatForward * w);
            Hat.localRotation = Quaternion.AngleAxis(BrushbuddyPoseMath.HatTilt * w, rightLocal) * restRot;
        }

        private void OnDestroy() => AvatarAppearance.Changed -= OnLocalChanged;

        private static Transform Find(Transform t, string name)
        {
            if (PlayerAvatar.RigNodeName(t.name) == name) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                Transform r = Find(t.GetChild(i), name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
