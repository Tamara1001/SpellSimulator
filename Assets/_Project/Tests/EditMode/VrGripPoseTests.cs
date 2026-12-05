using System.Linq;
using NUnit.Framework;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    public class VrGripPoseTests
    {
        [Test]
        public void Agarre_ElColliderDeshabilitadoLimitaElIndiceYAlSoltarSeAbre()
        {
            var model = Resources.Load<GameObject>(VrArmsRig.ModelResource);
            var clip = Resources.LoadAll<AnimationClip>(VrArmsRig.ModelResource).Single(c => c.name == VrArmsRig.GripClip);
            var instance = Object.Instantiate(model);
            var item = new GameObject("Objeto de prueba para el agarre");
            try
            {
                var bones = instance.GetComponentsInChildren<Transform>().ToDictionary(b => b.name);
                var grip = new VrGripPose();
                Assert.IsTrue(grip.Bind(bones, "L"));
                var left = bones["f_index.01.L"];
                var right = bones["f_index.01.R"];
                var pinky = bones["f_pinky.01.L"];
                clip.SampleAnimation(instance, 0f);
                grip.Capture(false);
                Quaternion open = left.localRotation;
                Quaternion rightOpen = right.localRotation;
                Quaternion pinkyOpen = pinky.localRotation;
                clip.SampleAnimation(instance, clip.length);
                grip.Capture(true);
                float fullAngle = Quaternion.Angle(open, left.localRotation);
                var collider = item.AddComponent<SphereCollider>();
                collider.enabled = false;
                collider.radius = 0.012f;
                clip.SampleAnimation(instance, clip.length * 0.55f);
                item.transform.position = bones["tip_index.L"].position;
                clip.SampleAnimation(instance, 0f);

                grip.Update(item, false, true, 0f, 1f);
                float limited = Quaternion.Angle(open, left.localRotation);
                Assert.Greater(limited, 1f);
                Assert.Less(limited, fullAngle - 5f);
                Assert.Greater(Quaternion.Angle(pinkyOpen, pinky.localRotation), 45f);
                Assert.Less(Quaternion.Angle(rightOpen, right.localRotation), 0.1f);

                collider.radius = 0.006f;
                grip.Update(item, false, false, 1f, 1f);
                Assert.Greater(Quaternion.Angle(open, left.localRotation), limited);

                grip.Update(null, false, false, 2f, 1f);
                Assert.Less(Quaternion.Angle(open, left.localRotation), 0.1f);
            }
            finally
            {
                Object.DestroyImmediate(item);
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void ColliderDeCajaDeshabilitado_RespetaRotacionYEscala()
        {
            var item = new GameObject("Caja de prueba para el agarre");
            try
            {
                var box = item.AddComponent<BoxCollider>();
                box.size = new Vector3(0.02f, 0.06f, 0.02f);
                box.enabled = false;
                item.transform.SetPositionAndRotation(Vector3.one, Quaternion.Euler(0f, 90f, 0f));
                item.transform.localScale = new Vector3(2f, 1f, 1f);

                Assert.IsTrue(VrGripShape.TryRead(box, out VrGripShape shape));
                Vector3 point = item.transform.TransformPoint(Vector3.right * 0.014f);
                Assert.IsFalse(shape.Intersects(point, 0.007f));
                Assert.IsTrue(shape.Intersects(point, 0.009f));
            }
            finally { Object.DestroyImmediate(item); }
        }
    }
}
