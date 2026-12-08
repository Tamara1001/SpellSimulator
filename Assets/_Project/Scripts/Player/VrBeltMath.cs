using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Cuentas puras del cinturón de inventario de VR (<see cref="VrInventoryBelt"/>): altura de la cintura, rumbo del cuerpo a partir
    /// de la cabeza (sin el cabeceo), posición de cada ranura, ranura más cercana a la mano y qué hace un Agarre junto a la cintura.
    /// Sin escena: se testea en EditMode.
    /// </summary>
    public static class VrBeltMath
    {
        /// <summary>La cintura queda a esta fracción de la altura de los ojos (medida desde los pies).</summary>
        public const float HeightRatio = 0.58f;
        /// <summary>Altura de ojos usable (m): por debajo o por encima se recorta (agachado, datos raros).</summary>
        public const float MinEye = 0.6f, MaxEye = 2.3f;
        /// <summary>Radio del cinturón alrededor del eje del cuerpo (m).</summary>
        public const float Radius = 0.27f;
        /// <summary>
        /// Distancia (m) de la mano a una ranura para agarrar de ella / para guardar lo de la mano. Generosos: la mano no se ve al
        /// buscar la cintura y el mando queda unos cm delante de la palma (en Quest costaba agarrar con 0,13 / 0,17).
        /// </summary>
        public const float GrabRadius = 0.17f, StowRadius = 0.22f;
        /// <summary>
        /// Del ojo al pivote del cuello, en el marco de la cabeza (m): abajo y atrás. Al bajar la vista para mirar el cinturón la
        /// cabeza gira sobre el cuello y los ojos se adelantan y bajan unos 10 cm; anclado al cuello, el cinturón no se escapa.
        /// </summary>
        public const float NeckDown = 0.11f, NeckBack = 0.09f;
        /// <summary>El cinturón no sigue giros de cabeza menores a esto (grados): se puede mirar a un costado sin que se mueva.</summary>
        public const float FollowDeadZone = 40f;
        /// <summary>Velocidad con que el cinturón alcanza al cuerpo (1/s).</summary>
        public const float FollowSpeed = 3f;

        public const int HotbarSlots = HotbarMath.BaseSlots;
        /// <summary>Ranuras de la barra: adelante, de -30° a +30° (0° = al frente, + = a la derecha).</summary>
        public const float HotbarFirstAngle = -30f, HotbarStep = 30f;
        /// <summary>El grimorio cuelga de la cadera izquierda; los frascos de tinta, de la derecha.</summary>
        public const float BookAngle = -72f, InkFirstAngle = 62f, InkStep = 19f;
        /// <summary>El grimorio cuelga un poco más abajo que el resto (m).</summary>
        public const float BookDrop = 0.06f;

        /// <summary>Altura (mundo) de la cintura: <see cref="HeightRatio"/> de la altura de ojos sobre los pies.</summary>
        public static float WaistY(float headY, float feetY)
        {
            float eye = Mathf.Clamp(headY - feetY, MinEye, MaxEye);
            return feetY + HeightRatio * eye;
        }

        /// <summary>Pivote del cuello a partir de la pose de la cabeza (ojos): no se mueve al cabecear.</summary>
        public static Vector3 NeckPivot(Vector3 headPosition, Quaternion headRotation)
            => headPosition + headRotation * new Vector3(0f, -NeckDown, -NeckBack);

        /// <summary>
        /// Centro de la cintura (mundo): bajo el cuello (el eje del cuerpo), a <see cref="HeightRatio"/> de la altura de ojos que
        /// tendría la cabeza derecha. No depende del cabeceo: mirar el cinturón no lo corre adelante ni abajo.
        /// </summary>
        public static Vector3 WaistCenter(Vector3 headPosition, Quaternion headRotation, float feetY)
        {
            Vector3 neck = NeckPivot(headPosition, headRotation);
            return new Vector3(neck.x, WaistY(neck.y + NeckDown, feetY), neck.z);
        }

        /// <summary>
        /// Rumbo horizontal (grados, 0 = +Z, + hacia +X) hacia donde mira el cuerpo según la cabeza. Mirando abajo (al cinturón) el
        /// frente aplanado se achica: se completa con el «arriba» de la cabeza, que en ese caso apunta hacia adelante. Así el rumbo
        /// no salta al bajar la vista y no depende del cabeceo.
        /// </summary>
        public static float BodyYaw(Vector3 headForward, Vector3 headUp)
        {
            float x = headForward.x - headUp.x * headForward.y;
            float z = headForward.z - headUp.z * headForward.y;
            if (x * x + z * z < 1e-6f) return 0f;
            return Mathf.Atan2(x, z) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// Suaviza el rumbo del cinturón: no se mueve mientras la cabeza quede dentro de <paramref name="deadZone"/>; fuera, la
        /// alcanza de a poco (solo el exceso). Devuelve el rumbo nuevo en (-180, 180].
        /// </summary>
        public static float FollowYaw(float beltYaw, float headYaw, float dt, float deadZone = FollowDeadZone, float speed = FollowSpeed)
        {
            float delta = Mathf.DeltaAngle(beltYaw, headYaw);
            float excess = Mathf.Abs(delta) - deadZone;
            if (excess > 0f) beltYaw += Mathf.Sign(delta) * excess * (1f - Mathf.Exp(-speed * Mathf.Max(0f, dt)));
            return Mathf.DeltaAngle(0f, beltYaw);
        }

        /// <summary>Angulo (grados) de una ranura de la barra (0 a 2).</summary>
        public static float HotbarAngle(int index) => HotbarFirstAngle + HotbarStep * index;

        /// <summary>Angulo (grados) del frasco <paramref name="order"/> (0 = el primero que se muestra).</summary>
        public static float InkAngle(int order) => InkFirstAngle + InkStep * order;

        /// <summary>Posición de una ranura relativa al centro de la cintura, en el marco del cuerpo (+Z al frente).</summary>
        public static Vector3 SlotOffset(float angleDeg, float drop = 0f, float radius = Radius)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * radius, -drop, Mathf.Cos(a) * radius);
        }

        /// <summary>Indice de la ranura más cercana a la mano dentro de <paramref name="maxDistance"/>; -1 si ninguna.</summary>
        /// <param name="usable">Ranuras visibles; null = todas.</param>
        public static int Nearest(Vector3 hand, Vector3[] slots, bool[] usable, int count, float maxDistance)
        {
            if (slots == null) return -1;
            int n = Mathf.Min(count, slots.Length);
            int best = -1;
            float bestSqr = maxDistance * maxDistance;
            for (int i = 0; i < n; i++)
            {
                if (usable != null && (i >= usable.Length || !usable[i])) continue;
                float sqr = (slots[i] - hand).sqrMagnitude;
                if (sqr > bestSqr) continue;
                bestSqr = sqr;
                best = i;
            }
            return best;
        }

        /// <summary>Lo que hace un Agarre junto al cinturón.</summary>
        public enum GrabAction { None, Equip, Stow }

        /// <summary>
        /// Ranura que se resalta para una mano según lo que haría su Agarre: la ranura a sacar, o al guardar, la de la herramienta
        /// (<paramref name="mainSlot"/>). -1 si el Agarre no haría nada en el cinturón.
        /// </summary>
        public static int HoverSlot(GrabAction action, int targetSlot, int mainSlot)
        {
            switch (action)
            {
                case GrabAction.Equip: return targetSlot;
                case GrabAction.Stow: return mainSlot >= 0 && mainSlot < HotbarSlots ? mainSlot : -1;
                default: return -1;
            }
        }

        /// <summary>
        /// Regla del Agarre en la cintura con una mano. <paramref name="nearSlot"/>: ranura de la barra al alcance (-1 si ninguna);
        /// <paramref name="nearBelt"/>: la mano está cerca de alguna ranura (para guardar). Con algo agarrado (no herramienta) en esa
        /// mano no hace nada: el Agarre es de lo agarrado. Si la ranura tiene un objeto distinto del que lleva la mano, lo equipa; si
        /// la mano lleva la herramienta y está junto al cinturón, la guarda en su ranura.
        /// </summary>
        public static GrabAction Decide(int nearSlot, bool slotHasItem, bool handHoldsMain, int mainSlot, bool handHoldsOther, bool nearBelt)
        {
            if (handHoldsOther) return GrabAction.None;
            if (nearSlot >= 0 && slotHasItem && !(handHoldsMain && nearSlot == mainSlot)) return GrabAction.Equip;
            if (handHoldsMain && (nearSlot >= 0 || nearBelt)) return GrabAction.Stow;
            return GrabAction.None;
        }
    }
}
