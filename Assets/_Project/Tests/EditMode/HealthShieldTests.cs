using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Combat;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// KI-216: quien cae al romperse el vidrio de la terraza perdía vida (100 → 87). La protección de la caída usaba
    /// Health.Invulnerable, que PlayerVitality reescribe cada 0,25 s; ahora es una protección apilable aparte.
    /// </summary>
    public class HealthShieldTests
    {
        [Test]
        public void Shield_SobreviveAQueSeReescribaInvulnerable_YSeApila()
        {
            var go = new GameObject("HealthShieldTest");
            try
            {
                var h = go.AddComponent<Health>();
                h.SetMax(100f);
                h.AddShield();
                h.Invulnerable = false;   // lo que hace PlayerVitality.ApplyProtection cada 0,25 s con «sin daño» apagado
                h.Damage(13f);
                Assert.AreEqual(100f, h.Current, "con la protección del vidrio no pierde vida aunque se reescriba Invulnerable");

                h.AddShield();            // dos vidrios a la vez
                h.RemoveShield();
                h.Damage(13f);
                Assert.AreEqual(100f, h.Current, "queda una protección");
                h.RemoveShield();
                h.RemoveShield();         // de más: no queda negativo
                Assert.IsFalse(h.Shielded);
                h.Damage(13f);
                Assert.AreEqual(87f, h.Current, "sin protecciones vuelve a recibir daño");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
