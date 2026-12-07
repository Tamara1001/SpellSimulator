using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Telas que flamean (ambiente vivo, decision de Tamara 2026-12-07): los constructores que antes fundian estandartes en la
    /// malla estatica de una estructura ahora arman la tela en su propio LowPolyMesh, con el pivote en el borde de arriba y la
    /// tela hacia -Y (cara a +Z), y la encolan con <see cref="Queue"/>. Despues de colocar la estructura, <see cref="Flush"/>
    /// crea un hijo por tela (no estatico, con <see cref="AmbientCloth"/>) para que el shader la ondule en runtime.
    /// </summary>
    internal static class MapCloth
    {
        private struct Piece
        {
            public string Name;
            public Matrix4x4 Local;
            public LowPolyMesh Mesh;
            public AmbientCloth.Kind Kind;
        }

        private static readonly List<Piece> pending = new List<Piece>();

        /// <summary>Encola una tela: <paramref name="local"/> es el pivote (borde de arriba) en el espacio de la estructura.</summary>
        public static void Queue(string name, Matrix4x4 local, LowPolyMesh mesh, AmbientCloth.Kind kind = AmbientCloth.Kind.Hanging) =>
            pending.Add(new Piece { Name = name, Local = local, Mesh = mesh, Kind = kind });

        /// <summary>Crea las telas encoladas como hijos de <paramref name="parent"/> y vacia la cola. Devuelve los triangulos.</summary>
        public static int Flush(Transform parent, Material material)
        {
            int tris = 0;
            for (int i = 0; i < pending.Count; i++)
            {
                Piece p = pending[i];
                Matrix4x4 world = parent.localToWorldMatrix * p.Local;
                string name = $"{p.Name}_{i}";
                var mesh = MapBuilder.SaveMesh(p.Mesh.Build($"Cloth_{parent.name}_{name}"));
                var go = MapBuilder.Place(name, parent, mesh, material, world.GetColumn(3), world.rotation);
                go.isStatic = false;   // flamea: el batching estatico la congelaria
                go.AddComponent<AmbientCloth>().Configure(p.Kind);
                tris += p.Mesh.TriangleCount;
            }
            pending.Clear();
            return tris;
        }

        /// <summary>Pone el componente de tela a un objeto ya armado con el pivote arriba (banderines, estandartes de campo).</summary>
        public static void Mark(GameObject go, AmbientCloth.Kind kind = AmbientCloth.Kind.Hanging)
        {
            go.isStatic = false;
            go.AddComponent<AmbientCloth>().Configure(kind);
        }
    }
}
