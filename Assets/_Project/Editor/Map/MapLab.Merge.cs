using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Laboratorio con menos objetos que dibujar (lab31): los marcos de los botones, las placas de lectura, los canales de las barras y el
    /// collar de LANZAR no se mueven ni cambian, así que terminan adentro de la malla de su mueble. Las tapas (se hunden), los rellenos de
    /// barra (crecen) y las marcas de elegido (se mueven) siguen aparte.
    /// </summary>
    public static partial class MapLab
    {
        /// <summary>Piezas quietas que esperan a entrar en la malla de su mueble (<see cref="FoldFixed"/>).</summary>
        private static readonly List<GameObject> fixedPieces = new List<GameObject>();

        /// <summary>Marca una pieza como quieta. Hasta <see cref="FoldFixed"/> es un objeto más, con su lugar normal.</summary>
        private static GameObject Fixed(GameObject piece)
        {
            fixedPieces.Add(piece);
            return piece;
        }

        /// <summary>
        /// Mete cada pieza quieta en la malla de su mueble (el hijo directo de <paramref name="bench"/> del que cuelga) y borra el objeto. La
        /// malla nueva es propia de cada mueble: la del FBX la comparten los dos escritorios. Si algo no cierra, la pieza queda como estaba.
        /// </summary>
        private static void FoldFixed(Transform bench)
        {
            var byFurniture = new Dictionary<Transform, List<GameObject>>();
            foreach (GameObject piece in fixedPieces)
            {
                Transform furniture = piece.transform;
                while (furniture.parent != null && furniture.parent != bench) furniture = furniture.parent;
                bool ok = furniture.parent == bench && furniture.gameObject != piece && furniture.TryGetComponent(out MeshRenderer body)
                    && body.sharedMaterial == piece.GetComponent<MeshRenderer>().sharedMaterial;
                if (!ok)
                {
                    Debug.LogWarning($"[MapLab] «{piece.name}» de {piece.transform.parent.name} no tiene mueble con su mismo material: queda suelta.");
                    continue;
                }
                if (!byFurniture.TryGetValue(furniture, out List<GameObject> list)) byFurniture[furniture] = list = new List<GameObject>();
                list.Add(piece);
            }
            fixedPieces.Clear();

            var read = new Dictionary<Mesh, MeshPieces.Data>();
            MeshPieces.Data DataOf(Mesh mesh)
            {
                if (!read.TryGetValue(mesh, out MeshPieces.Data data)) read[mesh] = data = MeshPieces.Read(mesh);
                return data;
            }
            foreach (KeyValuePair<Transform, List<GameObject>> entry in byFurniture)
            {
                var filter = entry.Key.GetComponent<MeshFilter>();
                var pieces = new List<MeshPieces.Piece> { new MeshPieces.Piece(DataOf(filter.sharedMesh), Matrix4x4.identity) };
                foreach (GameObject piece in entry.Value)
                    pieces.Add(new MeshPieces.Piece(DataOf(piece.GetComponent<MeshFilter>().sharedMesh), LocalTo(entry.Key, piece.transform)));
                filter.sharedMesh = SaveMerged("Lab31_" + entry.Key.name, pieces);
                foreach (GameObject piece in entry.Value) Object.DestroyImmediate(piece);
            }
        }

        /// <summary>Lugar de <paramref name="t"/> en el marco de <paramref name="ancestor"/>, multiplicando poses locales (sin el redondeo de pasar por el mundo).</summary>
        private static Matrix4x4 LocalTo(Transform ancestor, Transform t)
        {
            Matrix4x4 m = Matrix4x4.identity;
            for (; t != null && t != ancestor; t = t.parent) m = Matrix4x4.TRS(t.localPosition, t.localRotation, t.localScale) * m;
            return m;
        }

        private static Mesh SaveMerged(string name, IReadOnlyList<MeshPieces.Piece> pieces)
        {
            Mesh mesh = MapBuilder.SaveMesh(MeshPieces.Write(name, MeshPieces.Merge(pieces)));
            meshes[name] = mesh;
            return mesh;
        }

        /// <summary>Tapa de los botones − y + con el ícono en la misma malla (una por signo, compartida por todos).</summary>
        private static Mesh StepCap(Mesh cap, bool minus)
        {
            string name = minus ? "Lab31_CapMinus" : "Lab31_CapPlus";
            if (meshes.TryGetValue(name, out Mesh mesh)) return mesh;
            var b = new LowPolyMesh();
            const float len = 0.038f, bar = 0.009f, h = 0.003f;
            Vector3 at = new Vector3(0f, ButtonFaceY + 0.0005f + h * 0.5f, 0f);
            b.Box(Matrix4x4.Translate(at), new Vector3(len, h, bar), TextDark);
            if (!minus) b.Box(Matrix4x4.Translate(at), new Vector3(bar, h, len), TextDark);
            Mesh icon = b.Build("Icon");
            mesh = SaveMerged(name, new[]
            {
                new MeshPieces.Piece(MeshPieces.Read(cap), Matrix4x4.identity),
                new MeshPieces.Piece(MeshPieces.Read(icon), Matrix4x4.identity),
            });
            Object.DestroyImmediate(icon);
            return mesh;
        }
    }
}
