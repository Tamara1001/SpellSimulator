using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Geometría de contacto visual, incluso cuando una herramienta desactiva su collider al agarrarla.</summary>
    internal readonly struct VrGripShape
    {
        private readonly Vector3 center;
        private readonly Quaternion worldToBox;
        private readonly Vector3 boxExtents;
        private readonly Vector3 capsuleHalfAxis;
        private readonly float radius;
        private readonly MeshCollider convexMesh;

        private VrGripShape(Vector3 center, Quaternion worldToBox, Vector3 boxExtents,
            Vector3 capsuleHalfAxis = default, float radius = 0f, MeshCollider convexMesh = null)
        {
            this.center = center;
            this.worldToBox = worldToBox;
            this.boxExtents = boxExtents;
            this.capsuleHalfAxis = capsuleHalfAxis;
            this.radius = radius;
            this.convexMesh = convexMesh;
        }

        internal static bool TryRead(Collider collider, out VrGripShape shape)
        {
            shape = default;
            if (collider == null || !collider.gameObject.activeInHierarchy) return false;
            Transform frame = collider.transform;
            Vector3 scale = Abs(frame.lossyScale);
            switch (collider)
            {
                case BoxCollider box:
                    shape = Box(frame, scale, box.center, box.size);
                    return true;
                case SphereCollider sphere:
                    float sphereRadius = sphere.radius * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
                    shape = new VrGripShape(frame.TransformPoint(sphere.center), Quaternion.identity, Vector3.zero,
                        radius: sphereRadius);
                    return true;
                case CapsuleCollider capsule:
                    int axis = capsule.direction;
                    float capsuleRadius = capsule.radius * Mathf.Max(scale[(axis + 1) % 3], scale[(axis + 2) % 3]);
                    float straightHalfLength = Mathf.Max(0f, capsule.height * scale[axis] * 0.5f - capsuleRadius);
                    Vector3 halfAxis = Vector3.zero;
                    halfAxis[axis] = straightHalfLength;
                    shape = new VrGripShape(frame.TransformPoint(capsule.center), Quaternion.identity, Vector3.zero,
                        frame.TransformDirection(halfAxis), capsuleRadius);
                    return true;
                case MeshCollider mesh when mesh.sharedMesh != null:
                    if (mesh.enabled && mesh.convex)
                        shape = new VrGripShape(Vector3.zero, Quaternion.identity, Vector3.zero, convexMesh: mesh);
                    else
                    {
                        Bounds bounds = mesh.sharedMesh.bounds;
                        shape = Box(frame, scale, bounds.center, bounds.size);
                    }
                    return true;
                default:
                    Bounds worldBounds = collider.bounds;
                    if (worldBounds.size.sqrMagnitude <= 0f) return false;
                    shape = new VrGripShape(worldBounds.center, Quaternion.identity, worldBounds.extents);
                    return true;
            }
        }

        internal bool Intersects(Vector3 point, float probeRadius)
        {
            if (convexMesh != null)
                return (point - convexMesh.ClosestPoint(point)).sqrMagnitude <= probeRadius * probeRadius;

            Vector3 offset = point - center;
            if (radius > 0f)
            {
                float axisSquared = capsuleHalfAxis.sqrMagnitude;
                if (axisSquared > 0f)
                {
                    float along = Mathf.Clamp(Vector3.Dot(offset, capsuleHalfAxis) / axisSquared, -1f, 1f);
                    offset -= capsuleHalfAxis * along;
                }
                float sum = radius + probeRadius;
                return offset.sqrMagnitude <= sum * sum;
            }

            Vector3 outside = Vector3.Max(Vector3.zero, Abs(worldToBox * offset) - boxExtents);
            return outside.sqrMagnitude <= probeRadius * probeRadius;
        }

        private static VrGripShape Box(Transform frame, Vector3 scale, Vector3 center, Vector3 size) =>
            new VrGripShape(frame.TransformPoint(center), Quaternion.Inverse(frame.rotation), Vector3.Scale(size * 0.5f, scale));

        private static Vector3 Abs(Vector3 vector) => new Vector3(Mathf.Abs(vector.x), Mathf.Abs(vector.y), Mathf.Abs(vector.z));
    }
}
