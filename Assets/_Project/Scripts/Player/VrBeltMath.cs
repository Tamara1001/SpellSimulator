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
        /// buscar la cintura y el mando queda unos cm delante de la palma (en Quest costaba agarrar con 0,13 / 0,17; cinturon24: 0,20).
        /// </summary>
        public const float GrabRadius = 0.2f, StowRadius = 0.22f;
        /// <summary>
        /// cinturon24 (Tamara: «intento soltarlas y caen al piso»): soltar una herramienta a menos de esto (m) de una funda libre la
        /// guarda ahí. Se mide desde la mano o desde la herramienta, lo que quede más cerca.
        /// </summary>
        public const float DropRadius = 0.24f;
        /// <summary>Si dos fundas quedan a menos de esto (m) una de otra en distancia, gana la propia de la herramienta.</summary>
        public const float DropTieBreak = 0.03f;
        /// <summary>
        /// Soltar el agarre guarda solo si la mano se alejó del cinturón desde que tomó la herramienta (a más de DropRadius + esto):
        /// sacar una herramienta y soltar el agarre ahí mismo no la vuelve a guardar.
        /// </summary>
        public const float ArmMargin = 0.05f;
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
        /// <summary>Fundas de la barra: adelante, de -35° a +35° (0° = al frente, + = a la derecha). Separadas: 16 cm entre centros.</summary>
        public const float HotbarFirstAngle = -35f, HotbarStep = 35f;
        /// <summary>
        /// El grimorio cuelga de la cadera izquierda; la notita de gestos (solo con manos), entre el grimorio y la primera funda; los
        /// frascos de tinta, de la derecha.
        /// </summary>
        public const float BookAngle = -84f, NoteAngle = -59f, InkFirstAngle = 62f, InkStep = 19f;
        /// <summary>
        /// Cuánto cuelga cada cosa bajo el centro de la correa (m): la ranura (lo que se agarra) es el centro de la funda, del frasco,
        /// del libro o de la nota. La nota va metida en la correa y asoma por arriba (drop negativo).
        /// </summary>
        public const float HolsterDrop = 0.055f, FlaskDrop = 0.045f, BookDrop = 0.1f, NoteDrop = -0.045f;

        // ---------------------------------------------------------------- postura y calibración (cinturon21)

        /// <summary>De pie (como siempre), sentada (más alto y más afuera: no queda sobre los muslos) o a medida («Cinturón aquí»).</summary>
        public enum Posture { Standing = 0, Seated = 1, Custom = 2 }

        /// <summary>
        /// Sentada: la cintura queda a esta distancia bajo los ojos (m). La altura del personaje se fija en 1,75 m sentada o parada
        /// (KI-171), así que de pie la cintura sale 0,42 × 1,75 = 0,74 m bajo los ojos; sentada, la cintura real está a ~0,5 m.
        /// </summary>
        public const float SeatedDrop = 0.47f;
        /// <summary>Sentada, las ranuras van un poco más afuera (m): adelante están los muslos y los brazos se apoyan en ellos.</summary>
        public const float SeatedRadius = 0.31f;
        /// <summary>Límites de la calibración (m): una mano mal puesta no deja el cinturón en la cara ni en los pies.</summary>
        public const float MinDrop = 0.25f, MaxDrop = 0.95f, MinReach = 0.18f, MaxReach = 0.42f;
        /// <summary>Tiempo para calibrar después de apretar «Cinturón aquí» (s).</summary>
        public const float CalibrationTimeout = 12f;

        /// <summary>De pie: distancia de los ojos a la cintura (m) para esa altura de ojos sobre los pies.</summary>
        public static float StandingDrop(float eyeHeight) => (1f - HeightRatio) * Mathf.Clamp(eyeHeight, MinEye, MaxEye);

        /// <summary>Distancia de los ojos (cabeza derecha) a la cintura según la postura.</summary>
        public static float Drop(Posture posture, float eyeHeight, float customDrop)
        {
            switch (posture)
            {
                case Posture.Seated: return SeatedDrop;
                case Posture.Custom: return Mathf.Clamp(customDrop, MinDrop, MaxDrop);
                default: return StandingDrop(eyeHeight);
            }
        }

        /// <summary>Radio de las ranuras alrededor del eje del cuerpo según la postura.</summary>
        public static float Reach(Posture posture, float customReach)
        {
            switch (posture)
            {
                case Posture.Seated: return SeatedRadius;
                case Posture.Custom: return Mathf.Clamp(customReach, MinReach, MaxReach);
                default: return Radius;
            }
        }

        /// <summary>
        /// «Cinturón aquí»: con la mano puesta en la cintura real, la distancia de los ojos a la mano (vertical) y del eje del cuerpo a
        /// la mano (horizontal) pasan a ser la altura y el radio del cinturón. Recortados a <see cref="MinDrop"/>..<see cref="MaxReach"/>.
        /// </summary>
        public static void Calibrate(Vector3 headPosition, Quaternion headRotation, Vector3 hand, out float drop, out float reach)
        {
            Vector3 neck = NeckPivot(headPosition, headRotation);
            drop = Mathf.Clamp(neck.y + NeckDown - hand.y, MinDrop, MaxDrop);
            Vector3 flat = hand - neck;
            flat.y = 0f;
            reach = Mathf.Clamp(flat.magnitude, MinReach, MaxReach);
        }

        /// <summary>Centro de la correa (mundo): bajo el cuello, <paramref name="drop"/> metros por debajo de los ojos con la cabeza derecha.</summary>
        public static Vector3 WaistCenterAtDrop(Vector3 headPosition, Quaternion headRotation, float drop)
        {
            Vector3 neck = NeckPivot(headPosition, headRotation);
            return new Vector3(neck.x, neck.y + NeckDown - drop, neck.z);
        }

        /// <summary>
        /// Nivel de tinta del frasco (0..1): todos los usos de esa clase sobre lo que entra en el cinturón. Con algo de tinta nunca
        /// baja de <see cref="MinVisibleLevel"/> (que se vea que queda).
        /// </summary>
        public static float FlaskLevel(int totalUses, int usesPerCartridge, int maxCartridges)
        {
            if (totalUses <= 0) return 0f;
            float capacity = Mathf.Max(1, usesPerCartridge) * Mathf.Max(1, maxCartridges);
            return Mathf.Clamp(totalUses / capacity, MinVisibleLevel, 1f);
        }

        /// <summary>Nivel mínimo dibujado de un frasco con tinta.</summary>
        public const float MinVisibleLevel = 0.12f;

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

        /// <summary>
        /// cinturon22: ejes de la caja de un objeto ordenados por tamaño (vectores unitarios X, Y o Z): para acostar su maqueta en la
        /// etiqueta con lo largo a lo ancho y lo fino hacia los ojos.
        /// </summary>
        public static void SortAxes(Vector3 size, out Vector3 longest, out Vector3 middle, out Vector3 shortest)
        {
            Vector3 a = Vector3.right, b = Vector3.up, c = Vector3.forward;
            float sa = Mathf.Abs(size.x), sb = Mathf.Abs(size.y), sc = Mathf.Abs(size.z);
            if (sb > sa) { (a, b) = (b, a); (sa, sb) = (sb, sa); }
            if (sc > sa) { (a, c) = (c, a); (sa, sc) = (sc, sa); }
            if (sc > sb) { (b, c) = (c, b); }
            longest = a; middle = b; shortest = c;
        }

        /// <summary>Escala que hace entrar una caja de lados ordenados (largo ≥ medio ≥ corto) en los máximos dados.</summary>
        public static float FitScale(float longest, float middle, float shortest, float maxLongest, float maxMiddle, float maxShortest)
            => Mathf.Min(maxLongest / Mathf.Max(1e-4f, longest), Mathf.Min(maxMiddle / Mathf.Max(1e-4f, middle), maxShortest / Mathf.Max(1e-4f, shortest)));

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

        /// <summary>
        /// cinturon24: funda de la barra donde se guarda la herramienta al soltarla. La libre más cercana (vacía, o la propia
        /// <paramref name="ownSlot"/>, que está vacía mientras la herramienta está en la mano) a menos de <paramref name="maxDistance"/>
        /// de la mano o de la herramienta (cuenta la menor de las dos). Desempate: si la propia queda a menos de
        /// <see cref="DropTieBreak"/> de la mejor, gana la propia; entre otras iguales, la de menor índice. -1 si ninguna.
        /// </summary>
        public static int DropSlot(Vector3 hand, Vector3 tool, Vector3[] slots, bool[] free, int count, int ownSlot, float maxDistance = DropRadius)
        {
            if (slots == null) return -1;
            int n = Mathf.Min(count, slots.Length);
            int best = -1;
            float bestDistance = float.MaxValue, ownDistance = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                bool isFree = i == ownSlot || (free != null && i < free.Length && free[i]);
                if (!isFree) continue;
                float d = Mathf.Min(Vector3.Distance(hand, slots[i]), Vector3.Distance(tool, slots[i]));
                if (d > maxDistance) continue;
                if (i == ownSlot) ownDistance = d;
                if (d < bestDistance) { bestDistance = d; best = i; }
            }
            if (best >= 0 && best != ownSlot && ownDistance <= bestDistance + DropTieBreak) return ownSlot;
            return best;
        }

        /// <summary>
        /// cinturon24: la suelta del agarre queda «armada» (guardará) cuando la mano con la herramienta se alejó del cinturón:
        /// <paramref name="nearestSlotDistance"/> = distancia de la mano a la funda más cercana. Se desarma al tomar otra herramienta.
        /// </summary>
        public static bool Arm(bool armed, float nearestSlotDistance) => armed || nearestSlotDistance > DropRadius + ArmMargin;

        /// <summary>Distancia de un punto a la más cercana de las primeras <paramref name="count"/> ranuras (infinito si no hay).</summary>
        public static float NearestDistance(Vector3 point, Vector3[] slots, int count)
        {
            float best = float.PositiveInfinity;
            if (slots == null) return best;
            int n = Mathf.Min(count, slots.Length);
            for (int i = 0; i < n; i++) best = Mathf.Min(best, Vector3.Distance(point, slots[i]));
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
