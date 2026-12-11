using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.World
{
    /// <summary>
    /// Reflejo de un cuerpo (espejo18, <see cref="PlanarMirror"/>). Cada SkinnedMeshRenderer del cuerpo tiene un clon que
    /// comparte su malla y SUS huesos: la pose (marcha, manos, cabeza, cuerpo de VR) sale sola, sin copiar transforms. El clon
    /// usa el shader MirrorAvatar, que lo refleja en el vertice; su rootBone es un ancla puesta en el lugar reflejado, para que el
    /// culling lo vea donde se dibuja. Las mallas sueltas (el pelo y lo que cuelgue del cuerpo) se dibujan con
    /// <c>Graphics.RenderMesh</c> cada cuadro. El aspecto (piel, ropa, cara: property blocks de AvatarAppearance) se copia cada
    /// pocos cuadros, y si cambian las partes (otro peinado) el clon se rearma. Sin asignaciones por cuadro.
    /// avatar23: si cambia el aspecto (<see cref="MirrorSubjects.Version"/>: el vestidor del espejo, lo que llega por red) se rearma y copia en el
    /// mismo cuadro, sin esperar. Y el bloque que se pone sin índice (el color del pelo) también se copia: antes el pelo no cambiaba de color.
    /// </summary>
    internal sealed class MirrorAvatarCopy
    {
        private const int ScanInterval = 30, BlockInterval = 10;
        private static readonly Bounds AnchorBounds = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(3f, 3.5f, 3f));

        private sealed class Part
        {
            public MeshRenderer Source;
            public MeshFilter Filter;
            public Material[] Materials;
            public MaterialPropertyBlock[] Blocks;
        }

        private readonly Transform source;
        private readonly Transform anchor;
        private readonly int layer;
        private readonly List<SkinnedMeshRenderer> sourceSkins = new List<SkinnedMeshRenderer>();
        private readonly List<SkinnedMeshRenderer> cloneSkins = new List<SkinnedMeshRenderer>();
        private readonly List<int> cloneSlots = new List<int>();   // materiales de cada clon (sharedMaterials arma un arreglo nuevo)
        private readonly List<Part> parts = new List<Part>();
        private readonly List<Renderer> scan = new List<Renderer>();
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private int signature;
        private int lastScan = int.MinValue / 2, lastBlocks = int.MinValue / 2;
        private bool visible;
        private int version = int.MinValue;

        internal MirrorAvatarCopy(Transform source, Transform parent, int layer)
        {
            this.source = source;
            this.layer = layer;
            anchor = new GameObject("ReflejoAvatar_" + source.name) { hideFlags = HideFlags.DontSave, layer = layer }.transform;
            anchor.SetParent(parent, false);
            Rebuild();
        }

        internal bool IsVisible => visible;

        /// <summary>espejo30: último cuadro en que el espejo lo pidió (los objetos sueltos que ya no se piden se esconden y, pasado un rato, se borran).</summary>
        internal int Seen;

        /// <summary>espejo30: true si es un objeto suelto o agarrado (no un cuerpo): se borra solo cuando se deja de pedir.</summary>
        internal bool IsProp;

        private int Signature()
        {
            source.GetComponentsInChildren(true, scan);
            int s = scan.Count;
            for (int i = 0; i < scan.Count; i++) s = s * 31 + scan[i].GetInstanceID();
            return s;
        }

        private void Rebuild()
        {
            for (int i = 0; i < cloneSkins.Count; i++) if (cloneSkins[i] != null) Object.Destroy(cloneSkins[i].gameObject);
            sourceSkins.Clear();
            cloneSkins.Clear();
            cloneSlots.Clear();
            parts.Clear();
            signature = Signature();
            for (int i = 0; i < scan.Count; i++)
            {
                Renderer r = scan[i];
                if (r is SkinnedMeshRenderer skin)
                {
                    if (skin.sharedMesh == null) continue;
                    var go = new GameObject("Reflejo_" + skin.name) { hideFlags = HideFlags.DontSave, layer = layer };
                    go.transform.SetParent(anchor, false);
                    var clone = go.AddComponent<SkinnedMeshRenderer>();
                    clone.sharedMesh = skin.sharedMesh;
                    clone.bones = skin.bones;
                    clone.rootBone = anchor;
                    clone.localBounds = AnchorBounds;
                    clone.updateWhenOffscreen = false;
                    clone.quality = skin.quality;
                    clone.sharedMaterials = MirrorMaterials.Avatar(skin.sharedMaterials);
                    clone.shadowCastingMode = ShadowCastingMode.Off;
                    clone.receiveShadows = false;
                    clone.lightProbeUsage = LightProbeUsage.Off;
                    clone.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    clone.allowOcclusionWhenDynamic = false;   // bake25: el reflejo queda detras del muro y el occlusion culling lo borraria
                    clone.enabled = visible;
                    sourceSkins.Add(skin);
                    cloneSkins.Add(clone);
                    cloneSlots.Add(skin.sharedMaterials.Length);
                }
                else if (r is MeshRenderer mesh && mesh.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
                {
                    Material[] materials = MirrorMaterials.Avatar(mesh.sharedMaterials);
                    var blocks = new MaterialPropertyBlock[materials.Length];
                    for (int b = 0; b < blocks.Length; b++) blocks[b] = new MaterialPropertyBlock();
                    parts.Add(new Part { Source = mesh, Filter = filter, Materials = materials, Blocks = blocks });
                }
            }
            lastBlocks = int.MinValue / 2;
        }

        /// <summary>Prende o apaga el reflejo de este cuerpo.</summary>
        internal void SetVisible(bool on)
        {
            if (visible == on) return;
            visible = on;
            for (int i = 0; i < cloneSkins.Count; i++) if (cloneSkins[i] != null) cloneSkins[i].enabled = on && sourceSkins[i] != null && sourceSkins[i].enabled;
        }

        /// <summary>Reflejo de este cuadro en el plano <paramref name="plane"/> (lo llama el espejo activo, ya con las poses del cuadro).</summary>
        internal void Sync(Vector4 plane, int frame)
        {
            if (source == null) return;
            bool touched = version != MirrorSubjects.Version;
            if (touched || frame - lastScan >= ScanInterval)
            {
                version = MirrorSubjects.Version;
                lastScan = frame;
                if (Signature() != signature) Rebuild();
            }
            visible = true;
            anchor.SetPositionAndRotation(FakeMirrorMath.Reflect(plane, source.position), Quaternion.identity);
            bool blocks = touched || frame - lastBlocks >= BlockInterval;
            if (blocks) lastBlocks = frame;

            for (int i = 0; i < cloneSkins.Count; i++)
            {
                SkinnedMeshRenderer src = sourceSkins[i], clone = cloneSkins[i];
                if (clone == null) continue;
                bool show = src != null && src.enabled && src.gameObject.activeInHierarchy;
                clone.enabled = show;
                if (!show || !blocks) continue;
                int count = cloneSlots[i];
                for (int m = 0; m < count; m++)
                {
                    ReadBlock(src, block, m);
                    clone.SetPropertyBlock(block, m);
                }
            }

            for (int i = 0; i < parts.Count; i++)
            {
                Part part = parts[i];
                MeshRenderer src = part.Source;
                if (src == null || !src.enabled || !src.gameObject.activeInHierarchy) continue;
                Mesh mesh = part.Filter.sharedMesh;
                if (mesh == null) continue;
                Matrix4x4 matrix = src.localToWorldMatrix;
                Bounds bounds = FakeMirrorMath.ReflectBounds(plane, src.bounds);
                int subMeshes = Mathf.Min(mesh.subMeshCount, part.Materials.Length);
                for (int m = 0; m < subMeshes; m++)
                {
                    Material material = part.Materials[m];
                    if (material == null) continue;
                    if (blocks) ReadBlock(src, part.Blocks[m], m);
                    var rp = new RenderParams(material)
                    {
                        layer = layer,
                        shadowCastingMode = ShadowCastingMode.Off,
                        receiveShadows = false,
                        lightProbeUsage = LightProbeUsage.Off,
                        worldBounds = bounds,
                        matProps = part.Blocks[m],
                    };
                    Graphics.RenderMesh(rp, mesh, m, matrix);
                }
            }
        }

        /// <summary>
        /// avatar23: el bloque de un material: el de su índice o, si no tiene, el del renderer entero (AvatarAppearance pinta el pelo sin índice).
        /// </summary>
        private static void ReadBlock(Renderer src, MaterialPropertyBlock into, int index)
        {
            src.GetPropertyBlock(into, index);
            if (into.isEmpty) src.GetPropertyBlock(into);
        }

        /// <summary>Borra los clones.</summary>
        internal void Dispose()
        {
            if (anchor != null) Object.Destroy(anchor.gameObject);
        }
    }
}
