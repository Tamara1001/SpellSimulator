using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Cinturón y barra de la muñeca de VR: posiciones, rumbo del cuerpo, selección y gesto de la muñeca.</summary>
    public class VrInventoryMathTests
    {
        private const float Eps = 1e-4f;

        // ---------------------------------------------------------------- cinturón

        [Test]
        public void WaistY_EsUnaFraccionDeLaAlturaDeOjos()
        {
            Assert.AreEqual(VrBeltMath.HeightRatio * 1.65f, VrBeltMath.WaistY(1.65f, 0f), Eps);
            Assert.AreEqual(10f + VrBeltMath.HeightRatio * 1.05f, VrBeltMath.WaistY(11.05f, 10f), Eps, "agachado, sobre un piso alto");
            Assert.AreEqual(VrBeltMath.HeightRatio * VrBeltMath.MinEye, VrBeltMath.WaistY(0.1f, 0f), Eps, "recorta alturas absurdas");
        }

        [Test]
        public void BodyYaw_NoDependeDelCabeceo()
        {
            Quaternion yaw = Quaternion.Euler(0f, 60f, 0f);
            foreach (float pitch in new[] { -80f, -40f, 0f, 40f, 89f })
            {
                Quaternion head = yaw * Quaternion.Euler(pitch, 0f, 0f);
                Assert.AreEqual(60f, VrBeltMath.BodyYaw(head * Vector3.forward, head * Vector3.up), 0.5f, "cabeceo " + pitch);
            }
        }

        [Test]
        public void FollowYaw_IgnoraGirosChicosYAlcanzaLosGrandes()
        {
            Assert.AreEqual(0f, VrBeltMath.FollowYaw(0f, VrBeltMath.FollowDeadZone - 5f, 0.1f), Eps);
            float moved = VrBeltMath.FollowYaw(0f, 120f, 0.1f);
            Assert.Greater(moved, 0f);
            Assert.Less(moved, 120f - VrBeltMath.FollowDeadZone + Eps, "solo recorre el exceso sobre la zona muerta");
            float after = 0f;
            for (int i = 0; i < 200; i++) after = VrBeltMath.FollowYaw(after, 120f, 0.05f);
            Assert.AreEqual(120f - VrBeltMath.FollowDeadZone, after, 0.1f);
            Assert.Less(VrBeltMath.FollowYaw(170f, -170f, 10f, 5f, 3f), -170f + 5f + 0.1f, "cruza ±180 por el camino corto");
        }

        [Test]
        public void SlotOffset_RodeaLaCintura()
        {
            Vector3 front = VrBeltMath.SlotOffset(0f);
            Assert.AreEqual(0f, front.x, Eps);
            Assert.AreEqual(VrBeltMath.Radius, front.z, Eps);
            Vector3 right = VrBeltMath.SlotOffset(90f, 0.05f);
            Assert.AreEqual(VrBeltMath.Radius, right.x, Eps);
            Assert.AreEqual(-0.05f, right.y, Eps);
            Assert.Less(VrBeltMath.HotbarAngle(0), 0f, "la primera ranura queda a la izquierda");
            Assert.AreEqual(0f, VrBeltMath.HotbarAngle(1), Eps, "la del medio, al frente");
            Assert.Less(VrBeltMath.BookAngle, VrBeltMath.HotbarAngle(0), "el grimorio, en la cadera izquierda");
            Assert.Greater(VrBeltMath.InkAngle(0), VrBeltMath.HotbarAngle(2), "los frascos, en la derecha");
        }

        [Test]
        public void Nearest_EligeLaMasCercanaUsableDentroDelRadio()
        {
            var slots = new[] { new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0f, 0f), new Vector3(0.5f, 0f, 0f) };
            var usable = new[] { true, true, true };
            Assert.AreEqual(1, VrBeltMath.Nearest(new Vector3(0.08f, 0f, 0f), slots, usable, 3, 0.13f));
            Assert.AreEqual(-1, VrBeltMath.Nearest(new Vector3(0.3f, 0f, 0f), slots, usable, 3, 0.13f), "lejos de todas");
            usable[1] = false;
            Assert.AreEqual(0, VrBeltMath.Nearest(new Vector3(0.08f, 0f, 0f), slots, usable, 3, 0.13f), "salta la oculta");
            Assert.AreEqual(0, VrBeltMath.Nearest(Vector3.zero, slots, null, 1, 0.13f), "respeta la cantidad");
        }

        [Test]
        public void Decide_EquipaGuardaOIgnora()
        {
            Assert.AreEqual(VrBeltMath.GrabAction.Equip, VrBeltMath.Decide(1, true, false, -1, false, true), "mano libre en una ranura llena");
            Assert.AreEqual(VrBeltMath.GrabAction.Equip, VrBeltMath.Decide(1, true, true, 0, false, true), "cambia por otra herramienta");
            Assert.AreEqual(VrBeltMath.GrabAction.Stow, VrBeltMath.Decide(0, true, true, 0, false, true), "su propia ranura la guarda");
            Assert.AreEqual(VrBeltMath.GrabAction.Stow, VrBeltMath.Decide(2, false, true, 0, false, true), "ranura vacia: guarda");
            Assert.AreEqual(VrBeltMath.GrabAction.Stow, VrBeltMath.Decide(-1, false, true, 0, false, true), "junto a la cintura");
            Assert.AreEqual(VrBeltMath.GrabAction.None, VrBeltMath.Decide(-1, false, true, 0, false, false), "lejos de la cintura");
            Assert.AreEqual(VrBeltMath.GrabAction.None, VrBeltMath.Decide(2, false, false, -1, false, true), "mano libre, ranura vacia");
            Assert.AreEqual(VrBeltMath.GrabAction.None, VrBeltMath.Decide(1, true, false, -1, true, true), "lleva algo agarrado");
        }

        [Test]
        public void WaistCenter_NoSeMueveAlMirarElCinturon()
        {
            // Cuello fijo; la cabeza gira sobre él (mirar al frente, abajo al cinturón, de costado y abajo).
            var neck = new Vector3(1f, 1.5f, 2f);
            Vector3 eyeOffset = new Vector3(0f, VrBeltMath.NeckDown, VrBeltMath.NeckBack);
            Vector3 expected = VrBeltMath.WaistCenter(neck + eyeOffset, Quaternion.identity, 0f);
            Assert.AreEqual(neck.x, expected.x, Eps);
            Assert.AreEqual(neck.z, expected.z, Eps);
            foreach (Quaternion head in new[] { Quaternion.Euler(60f, 0f, 0f), Quaternion.Euler(80f, 35f, 0f), Quaternion.Euler(-20f, -90f, 10f) })
            {
                Vector3 c = VrBeltMath.WaistCenter(neck + head * eyeOffset, head, 0f);
                Assert.Less((c - expected).magnitude, 1e-3f, "cabeza " + head.eulerAngles);
            }
            // Antes (anclado a los ojos): mirar abajo 60° corría la cintura ~5 cm adelante y ~8 cm abajo.
            Vector3 eyesDown = neck + Quaternion.Euler(60f, 0f, 0f) * eyeOffset;
            Assert.Greater(eyesDown.z - (neck + eyeOffset).z, 0.04f, "los ojos sí se adelantan al mirar abajo");
        }

        [Test]
        public void Radios_AlcanzanYDecideLaRanuraMasCercana()
        {
            float spacing = (VrBeltMath.SlotOffset(VrBeltMath.HotbarAngle(1)) - VrBeltMath.SlotOffset(VrBeltMath.HotbarAngle(0))).magnitude;
            Assert.Greater(VrBeltMath.GrabRadius, spacing * 0.5f, "entre dos ranuras siempre hay una al alcance");
            Assert.GreaterOrEqual(VrBeltMath.StowRadius, VrBeltMath.GrabRadius);
            // Los radios se solapan: decide la más cercana. Justo sobre una ranura gana ella, no la vecina.
            var slots = new[] { VrBeltMath.SlotOffset(VrBeltMath.HotbarAngle(2)), VrBeltMath.SlotOffset(VrBeltMath.InkAngle(0)) };
            Assert.AreEqual(0, VrBeltMath.Nearest(slots[0], slots, null, 2, VrBeltMath.GrabRadius));
            Assert.AreEqual(1, VrBeltMath.Nearest(slots[1], slots, null, 2, VrBeltMath.GrabRadius));
        }

        [Test]
        public void HoverSlot_ResaltaLoQueHariaElAgarre()
        {
            Assert.AreEqual(2, VrBeltMath.HoverSlot(VrBeltMath.GrabAction.Equip, 2, 0), "sacar: la ranura tocada");
            Assert.AreEqual(0, VrBeltMath.HoverSlot(VrBeltMath.GrabAction.Stow, -1, 0), "guardar: la ranura de la herramienta");
            Assert.AreEqual(-1, VrBeltMath.HoverSlot(VrBeltMath.GrabAction.Stow, -1, -1), "herramienta sin ranura");
            Assert.AreEqual(-1, VrBeltMath.HoverSlot(VrBeltMath.GrabAction.None, 1, 0), "nada que hacer: nada resaltado");
        }

        [Test]
        public void Postura_SentadaQuedaMasAltaYMasAfueraQueDePie()
        {
            float standing = VrBeltMath.Drop(VrBeltMath.Posture.Standing, 1.75f, 0f);
            Assert.AreEqual((1f - VrBeltMath.HeightRatio) * 1.75f, standing, Eps, "de pie: como siempre");
            float seated = VrBeltMath.Drop(VrBeltMath.Posture.Seated, 1.75f, 0f);
            Assert.Less(seated, standing - 0.15f, "sentada: al menos 15 cm más arriba (KI-171 fija la altura en 1,75 m)");
            Assert.Greater(VrBeltMath.Reach(VrBeltMath.Posture.Seated, 0f), VrBeltMath.Reach(VrBeltMath.Posture.Standing, 0f), "sentada: más afuera (los muslos)");
            Assert.AreEqual(0.5f, VrBeltMath.Drop(VrBeltMath.Posture.Custom, 1.75f, 0.5f), Eps, "a medida: lo calibrado");
            Assert.AreEqual(VrBeltMath.MaxDrop, VrBeltMath.Drop(VrBeltMath.Posture.Custom, 1.75f, 3f), Eps, "a medida: recortado");
            Assert.AreEqual(VrBeltMath.MinReach, VrBeltMath.Reach(VrBeltMath.Posture.Custom, 0.01f), Eps);
        }

        [Test]
        public void Calibrar_LaManoEnLaCinturaDaAlturaYRadio()
        {
            // Cabeza derecha con el cuello en (0, 1.5, 0): ojos a NeckDown arriba y NeckBack adelante.
            var neck = new Vector3(0f, 1.5f, 0f);
            Vector3 eyes = neck + new Vector3(0f, VrBeltMath.NeckDown, VrBeltMath.NeckBack);
            Quaternion headDown = Quaternion.Euler(50f, 20f, 0f); // mirando la cintura, de costado
            Vector3 eyesDown = neck + headDown * new Vector3(0f, VrBeltMath.NeckDown, VrBeltMath.NeckBack);
            var hand = new Vector3(0.1f, 1.5f + VrBeltMath.NeckDown - 0.55f, 0.24f);
            VrBeltMath.Calibrate(eyesDown, headDown, hand, out float drop, out float reach);
            Assert.AreEqual(0.55f, drop, 1e-3f, "la mano 55 cm bajo los ojos (con la cabeza derecha)");
            Assert.AreEqual(new Vector2(0.1f, 0.24f).magnitude, reach, 1e-3f, "distancia horizontal al eje del cuerpo");
            // Y el cinturón queda donde estaba la mano (a la altura).
            Vector3 center = VrBeltMath.WaistCenterAtDrop(eyes, Quaternion.identity, drop);
            Assert.AreEqual(hand.y, center.y, 1e-3f);
            VrBeltMath.Calibrate(eyes, Quaternion.identity, eyes + Vector3.down * 2f, out drop, out reach);
            Assert.AreEqual(VrBeltMath.MaxDrop, drop, Eps, "mano en el piso: recortado");
            Assert.AreEqual(VrBeltMath.MinReach, reach, Eps, "mano pegada al cuerpo: radio mínimo");
        }

        [Test]
        public void Frasco_NivelSegunLosUsosQueQuedan()
        {
            Assert.AreEqual(0f, VrBeltMath.FlaskLevel(0, 5, 4), Eps, "vacío");
            Assert.AreEqual(1f, VrBeltMath.FlaskLevel(20, 5, 4), Eps, "lleno");
            Assert.AreEqual(0.5f, VrBeltMath.FlaskLevel(10, 5, 4), Eps);
            Assert.AreEqual(VrBeltMath.MinVisibleLevel, VrBeltMath.FlaskLevel(1, 5, 4), Eps, "con algo de tinta se ve");
            Assert.AreEqual(1f, VrBeltMath.FlaskLevel(30, 5, 4), Eps, "no pasa de lleno");
        }

        [Test]
        public void Postura_MenuRecorreDePieSentadaYAMedida()
        {
            Assert.AreEqual(VrBeltMath.Posture.Seated, PlayerSettings.NextVrBeltPosture(VrBeltMath.Posture.Standing, false));
            Assert.AreEqual(VrBeltMath.Posture.Standing, PlayerSettings.NextVrBeltPosture(VrBeltMath.Posture.Seated, false), "sin calibrar no hay «A medida»");
            Assert.AreEqual(VrBeltMath.Posture.Custom, PlayerSettings.NextVrBeltPosture(VrBeltMath.Posture.Seated, true));
            Assert.AreEqual(VrBeltMath.Posture.Standing, PlayerSettings.NextVrBeltPosture(VrBeltMath.Posture.Custom, true));
            Assert.AreEqual("Sentada", PlayerSettings.VrBeltPostureLabel(VrBeltMath.Posture.Seated));
        }

        [Test]
        public void Disposicion_NotaEntreGrimorioYFundasYSeparadas()
        {
            Assert.Less(VrBeltMath.BookAngle, VrBeltMath.NoteAngle);
            Assert.Less(VrBeltMath.NoteAngle, VrBeltMath.HotbarAngle(0));
            float noteToSlot = (VrBeltMath.SlotOffset(VrBeltMath.NoteAngle, VrBeltMath.NoteDrop) - VrBeltMath.SlotOffset(VrBeltMath.HotbarAngle(0), VrBeltMath.HolsterDrop)).magnitude;
            Assert.Greater(noteToSlot, 0.1f, "la notita no se confunde con la primera funda");
            Assert.Less(VrBeltMath.NoteDrop, 0f, "la notita asoma por arriba de la correa");
        }

        [Test]
        public void Mallas_CorreaYAroTienenLasMedidasPedidas()
        {
            var mesh = new Mesh();
            VrBeltMeshes.FillArc(mesh, 0.25f, 0.045f, 0.012f, -90f, 90f, 12);
            Assert.AreEqual(VrBeltMeshes.ArcVertexCount(12), mesh.vertexCount);
            Assert.AreEqual((12 * 4 + 2) * 2, mesh.triangles.Length / 3);
            Assert.AreEqual(0.262f, mesh.bounds.max.x, 1e-3f, "radio exterior a la derecha");
            Assert.AreEqual(0.0225f, mesh.bounds.max.y, 1e-4f, "medio alto");
            Assert.AreEqual(0f, mesh.bounds.min.z, 1e-3f, "de -90° a 90°: nada detrás");
            Mesh torus = VrBeltMeshes.Torus(0.03f, 0.004f, 16, 6, "t");
            Assert.AreEqual(VrBeltMeshes.TorusVertexCount(16, 6), torus.vertexCount);
            Assert.AreEqual(0.034f, torus.bounds.max.x, 1e-3f);
            Assert.AreEqual(0.004f, torus.bounds.max.z, 1e-3f);
            Object.DestroyImmediate(mesh);
            Object.DestroyImmediate(torus);
        }

        [Test]
        public void Mallas_FundaRedondeadaYTapaCerradasYDeFrenteAfuera()
        {
            Mesh pouch = VrBeltMeshes.Pouch(0.085f, 0.075f, 0.036f, 0.8f, 0.012f, 0.012f, 3, 3, 3, "p");
            Assert.AreEqual(VrBeltMeshes.PouchVertexCount(3, 3, 3), pouch.vertexCount);
            Assert.AreEqual(0.0425f, pouch.bounds.max.x, 1e-4f, "ancho arriba");
            Assert.AreEqual(0.0375f, pouch.bounds.max.y, 1e-4f);
            Assert.AreEqual(-0.0375f, pouch.bounds.min.y, 1e-4f);
            float pouchVolume = SignedVolume(pouch), box = 0.085f * 0.075f * 0.036f;
            Assert.That(pouchVolume, Is.InRange(box * 0.55f, box), "cerrada, con las caras hacia afuera y más chica que la caja");
            // Convexa: cada cara mira hacia afuera del centro.
            Vector3[] v = pouch.vertices;
            int[] t = pouch.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-14f) continue;
                Assert.Greater(Vector3.Dot(n, (a + b + c) / 3f), 0f, "cara " + i / 3 + " mira para adentro");
            }

            Mesh flap = VrBeltMeshes.Flap(0.091f, 0.042f, 0.0395f, 0.034f, 0.011f, 0.004f, 0f, 4, 2, "f");
            Assert.AreEqual(VrBeltMeshes.FlapVertexCount(4, 2), flap.vertexCount);
            Assert.AreEqual(0.0455f, flap.bounds.max.x, 1e-4f);
            Assert.AreEqual(0.0415f, flap.bounds.max.y, 1e-4f, "arriba: boca + medio espesor");
            Assert.AreEqual(0.0055f, flap.bounds.min.y, 1e-4f, "cae 3,4 cm por el frente");
            Assert.AreEqual(0.023f, flap.bounds.max.z, 1e-4f, "frente + medio espesor");
            Assert.Greater(SignedVolume(flap), 0f, "tapa cerrada con las caras hacia afuera");
            Object.DestroyImmediate(pouch);
            Object.DestroyImmediate(flap);
        }

        /// <summary>Volumen con signo (positivo si las caras miran hacia afuera con la convención de Unity).</summary>
        private static float SignedVolume(Mesh mesh)
        {
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            float sum = 0f;
            for (int i = 0; i < t.Length; i += 3) sum += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
            return sum / 6f;
        }

        [Test]
        public void Maqueta_AcostadaConLoLargoAncho_YEntraEnLaEtiqueta()
        {
            // Varita parada (alta en Y), más gruesa en X que en Z.
            VrBeltMath.SortAxes(new Vector3(0.03f, 0.25f, 0.02f), out Vector3 longest, out Vector3 middle, out Vector3 shortest);
            Assert.AreEqual(Vector3.up, longest);
            Assert.AreEqual(Vector3.right, middle);
            Assert.AreEqual(Vector3.forward, shortest);
            VrBeltMath.SortAxes(new Vector3(0.1f, 0.05f, 0.2f), out longest, out middle, out shortest);
            Assert.AreEqual(Vector3.forward, longest);
            Assert.AreEqual(Vector3.right, middle);
            Assert.AreEqual(Vector3.up, shortest);
            // Una varita de 25 cm queda de 5,2 cm; un sello cúbico de 9 cm, limitado por lo fino (3 cm).
            Assert.AreEqual(0.052f / 0.25f, VrBeltMath.FitScale(0.25f, 0.03f, 0.02f, 0.052f, 0.04f, 0.03f), 1e-5f);
            Assert.AreEqual(0.03f / 0.09f, VrBeltMath.FitScale(0.09f, 0.09f, 0.09f, 0.052f, 0.04f, 0.03f), 1e-5f);
            Assert.Greater(VrBeltMath.FitScale(0f, 0f, 0f, 0.052f, 0.04f, 0.03f), 0f, "sin división por cero");
        }

        private static Vector3[] HotbarSlots()
        {
            var slots = new Vector3[VrBeltMath.HotbarSlots];
            for (int i = 0; i < slots.Length; i++) slots[i] = VrBeltMath.SlotOffset(VrBeltMath.HotbarAngle(i), VrBeltMath.HolsterDrop);
            return slots;
        }

        [Test]
        public void Soltar_GuardaEnLaFundaLibreMasCercanaHasta24cm()
        {
            Vector3[] slots = HotbarSlots();
            var free = new[] { true, true, true };
            Vector3 far = new Vector3(5f, 5f, 5f);
            // 20 cm afuera de la funda del medio: se guarda ahí.
            Assert.AreEqual(1, VrBeltMath.DropSlot(slots[1] + Vector3.forward * 0.2f, far, slots, free, 3, -1));
            // 30 cm: cae al piso.
            Assert.AreEqual(-1, VrBeltMath.DropSlot(slots[1] + Vector3.forward * 0.3f, far, slots, free, 3, -1));
            // La del medio ocupada: la libre más cercana.
            free[1] = false;
            int slot = VrBeltMath.DropSlot(slots[1] + Vector3.forward * 0.05f + Vector3.right * 0.02f, far, slots, free, 3, -1);
            Assert.AreEqual(2, slot, "la de la derecha está más cerca de una mano corrida a la derecha");
            // Ocupada pero es la propia (la herramienta está en la mano): cuenta como libre.
            Assert.AreEqual(1, VrBeltMath.DropSlot(slots[1] + Vector3.forward * 0.05f, far, slots, free, 3, 1));
        }

        [Test]
        public void Soltar_MideDesdeLaManoODesdeLaHerramienta_YLaPropiaGanaElEmpate()
        {
            Vector3[] slots = HotbarSlots();
            var free = new[] { true, true, true };
            // La mano lejos, pero la punta de la herramienta junto a la funda 3: se guarda ahí.
            Assert.AreEqual(2, VrBeltMath.DropSlot(slots[2] + Vector3.forward * 0.4f, slots[2] + Vector3.forward * 0.03f, slots, free, 3, -1));
            // Justo entre la 1 y la 2, apenas más cerca de la 2: gana la propia (1) por el desempate.
            Vector3 between = Vector3.Lerp(slots[0], slots[1], 0.51f);
            Assert.AreEqual(1, VrBeltMath.DropSlot(between, between, slots, free, 3, -1), "sin propia: la más cercana");
            Assert.AreEqual(0, VrBeltMath.DropSlot(between, between, slots, free, 3, 0), "con propia a menos de 3 cm de diferencia: la propia");
            // Ninguna libre: nada.
            Assert.AreEqual(-1, VrBeltMath.DropSlot(slots[0], slots[0], slots, new[] { false, false, false }, 3, -1));
        }

        [Test]
        public void Soltar_ElAgarreGuardaSoloSiLaManoSeAlejoDelCinturon()
        {
            Assert.IsFalse(VrBeltMath.Arm(false, 0.1f), "recién sacada, junto a la funda");
            Assert.IsFalse(VrBeltMath.Arm(false, VrBeltMath.DropRadius + 0.01f), "todavía en el borde");
            Assert.IsTrue(VrBeltMath.Arm(false, VrBeltMath.DropRadius + VrBeltMath.ArmMargin + 0.01f));
            Assert.IsTrue(VrBeltMath.Arm(true, 0.05f), "ya armada, al volver sigue armada");
            Assert.AreEqual(0.2f, VrBeltMath.NearestDistance(new Vector3(0f, 0f, 0.2f), new[] { Vector3.zero, Vector3.one }, 2), 1e-5f);
            Assert.IsTrue(float.IsPositiveInfinity(VrBeltMath.NearestDistance(Vector3.zero, new Vector3[0], 3)));
        }

        // ---------------------------------------------------------------- muñeca

        [Test]
        public void Wrist_Wants_ConHisteresis()
        {
            Assert.IsTrue(VrWristMath.Wants(false, 0.8f, 0.9f, 0.4f, false));
            Assert.IsFalse(VrWristMath.Wants(false, 0.2f, 0.9f, 0.4f, false), "muñeca de costado");
            Assert.IsFalse(VrWristMath.Wants(false, 0.8f, 0.4f, 0.4f, false), "sin mirarla");
            Assert.IsFalse(VrWristMath.Wants(false, 0.8f, 0.9f, 1.2f, false), "lejos");
            Assert.IsFalse(VrWristMath.Wants(true, 0.8f, 0.9f, 0.4f, true), "menu abierto");
            Assert.IsFalse(VrWristMath.Wants(false, 0.45f, 0.65f, 0.4f, false), "no aparece en el borde");
            Assert.IsTrue(VrWristMath.Wants(true, 0.45f, 0.65f, 0.4f, false), "pero sigue si ya estaba");
        }

        [Test]
        public void Wrist_CellAt_CoincideConLasCeldasDibujadas()
        {
            float y = VrWristMath.CellsTop + 10f;
            Assert.AreEqual(0, VrWristMath.CellAt(new Vector2(VrWristMath.CellX(0) + 5f, y), 5));
            Assert.AreEqual(2, VrWristMath.CellAt(new Vector2(VrWristMath.CellX(2) + VrWristMath.CellWidth - 1f, y), 5));
            Assert.AreEqual(-1, VrWristMath.CellAt(new Vector2(VrWristMath.CellX(0) + VrWristMath.CellWidth + 2f, y), 5), "entre celdas");
            Assert.AreEqual(-1, VrWristMath.CellAt(new Vector2(VrWristMath.CellX(3) + 5f, y), 3), "celda que no existe");
            Assert.AreEqual(-1, VrWristMath.CellAt(new Vector2(VrWristMath.CellX(0) + 5f, VrWristMath.CellsTop - 1f), 3), "arriba");
            Assert.AreEqual(-1, VrWristMath.CellAt(new Vector2(VrWristMath.CellsLeft - 1f, y), 3), "a la izquierda");
            Assert.LessOrEqual(VrWristMath.CellX(VrWristMath.MaxCells - 1) + VrWristMath.CellWidth, VrWristMath.PanelWidth, "entran todas");
        }

        [Test]
        public void Wrist_LocalToPixelYToque()
        {
            Assert.AreEqual(Vector2.zero, VrWristMath.LocalToPixel(new Vector2(-0.5f, 0.5f)));
            Assert.AreEqual(new Vector2(VrWristMath.PanelWidth, VrWristMath.PanelHeight), VrWristMath.LocalToPixel(new Vector2(0.5f, -0.5f)));
            Assert.IsTrue(VrWristMath.IsTouching(new Vector3(0.1f, -0.2f, 0.02f)));
            Assert.IsFalse(VrWristMath.IsTouching(new Vector3(0.1f, -0.2f, 0.2f)), "lejos del plano");
            Assert.IsFalse(VrWristMath.IsTouching(new Vector3(0.7f, 0f, 0f)), "fuera del panel");
        }

        // ---------------------------------------------------------------- tinta

        [Test]
        public void Stock_SetActive_EligeSoloClasesConCartuchos()
        {
            var stock = new InkCartridgeStock();
            stock.SetBelt(true);
            Assert.IsTrue(stock.TryAdd(InkKind.Normal));
            Assert.IsTrue(stock.TryAdd(InkKind.Powerful));
            int changes = 0;
            stock.Changed += () => changes++;
            Assert.IsFalse(stock.SetActive(InkKind.Resistant), "sin cartuchos de esa clase");
            Assert.IsTrue(stock.SetActive(InkKind.Powerful));
            Assert.AreEqual(InkKind.Powerful, stock.ActiveKind);
            Assert.IsTrue(stock.SetActive(InkKind.Powerful), "ya activa");
            Assert.AreEqual(1, changes, "avisa solo si cambia");
        }
    }
}
