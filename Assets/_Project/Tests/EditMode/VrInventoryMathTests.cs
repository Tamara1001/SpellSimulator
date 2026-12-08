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
