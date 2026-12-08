using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Soltar desde la mano principal (matriz de agarre): la herramienta no choca con el jugador hasta separarse.</summary>
    public class HeldBodySafetyTests
    {
        private readonly List<GameObject> created = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in created) if (go != null) Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject New(string name)
        {
            var go = new GameObject(name);
            created.Add(go);
            return go;
        }

        [Test]
        public void ReleaseGrace_IgnoraAlJugadorSinVolverTrigger()
        {
            GameObject player = New("Jugador");
            var capsule = player.AddComponent<CapsuleCollider>();
            GameObject tool = New("Pluma");
            var box = tool.AddComponent<BoxCollider>();
            tool.AddComponent<Rigidbody>();

            HeldBodySafety safety = HeldBodySafety.ReleaseGrace(tool, player.transform);

            Assert.IsNotNull(safety);
            Assert.IsTrue(safety.IgnoringPlayer, "periodo de gracia activo");
            Assert.IsFalse(safety.Holding, "ya no esta en la mano");
            Assert.IsTrue(Physics.GetIgnoreCollision(box, capsule), "no choca con la capsula");
            Assert.IsFalse(box.isTrigger, "sigue solida contra el mundo");
        }

        [Test]
        public void ReleaseGrace_SinJugador_NoHaceNada()
        {
            GameObject tool = New("Pluma");
            tool.AddComponent<BoxCollider>();
            Assert.IsNull(HeldBodySafety.ReleaseGrace(tool, null));
            Assert.IsNull(tool.GetComponent<HeldBodySafety>());
        }

        [Test]
        public void ReleaseGrace_NoIgnoraTriggersDelJugador()
        {
            GameObject player = New("Jugador");
            var trigger = player.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            GameObject tool = New("Pluma");
            var box = tool.AddComponent<BoxCollider>();
            HeldBodySafety.ReleaseGrace(tool, player.transform);
            Assert.IsFalse(Physics.GetIgnoreCollision(box, trigger));
        }
    }
}
