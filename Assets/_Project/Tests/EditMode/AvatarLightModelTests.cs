using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>El cuerpo liviano importado: dos mallas (la tercera es el pelo) y los mismos huesos y anclas que el modelo por piezas.</summary>
    public class AvatarLightModelTests
    {
        private static GameObject Light => Resources.Load<GameObject>(PlayerAvatar.LightModelResource);
        private static GameObject Parts => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Avatars/GenericAvatar.fbx");

        [Test]
        public void DosMallas_ConPaletaYCara()
        {
            Assert.IsNotNull(Light, PlayerAvatar.LightModelResource);
            Renderer[] renderers = Light.GetComponentsInChildren<Renderer>(true);
            Assert.AreEqual(2, renderers.Length);
            var names = new HashSet<string>();
            foreach (Renderer r in renderers)
            {
                Assert.AreEqual(1, r.sharedMaterials.Length, r.name);
                names.Add(r.sharedMaterial.name);
            }
            Assert.IsTrue(names.SetEquals(new[] { AvatarPalette.MaterialName, "Avatar_Face" }), string.Join(", ", names));
        }

        [Test]
        public void HuesosYAnclas_EnElMismoLugar()
        {
            var light = new Dictionary<string, Transform>();
            foreach (Transform t in Light.GetComponentsInChildren<Transform>(true)) light.TryAdd(PlayerAvatar.RigNodeName(t.name), t);
            foreach (Transform t in Parts.GetComponentsInChildren<Transform>(true))
            {
                if (t == Parts.transform || t.GetComponent<Renderer>() != null) continue;
                string name = PlayerAvatar.RigNodeName(t.name);
                Assert.IsTrue(light.TryGetValue(name, out Transform same), "falta " + name);
                Assert.Less(Vector3.Distance(t.position, same.position), 1e-3f, name);
                Assert.Less(Quaternion.Angle(t.rotation, same.rotation), 0.1f, name);
            }
        }

        [Test]
        public void LargoDeLaMano_IgualAlDelModeloPorPiezas() =>
            Assert.AreEqual(PlayerAvatar.HandLength(Parts.transform), PlayerAvatar.HandLength(Light.transform), 1e-3f);
    }
}
