using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// optim27a (C1, aprobado por Tamara): deja hechos en la escena los colliders de los trozos de 10 m del suelo blando, para que el
    /// juego no los cree ni los cocine al cargar (era lo más pesado del arranque). Las mallas van juntas en un solo asset
    /// (<see cref="AssetPath"/>, una submalla por trozo) y los objetos <c>TerrainCol_x_z</c> quedan como hijos de «Terrain» con su
    /// <see cref="MeshCollider"/> <b>apagado</b>: en el editor sigue chocando el suelo entero, que leen otros pasos del Build
    /// (MapDetails, MapBeacons, el follaje). Al cargar, <see cref="SoftGround"/> los prende y apaga el entero (<see cref="SoftGroundColliders"/>).
    /// El reparto es el mismo que en juego (<see cref="SoftGroundSplit"/>). Con «Prebake Collision Meshes» (PhysicsSettingsSetup) la
    /// colisión de estas mallas, y la de todos los MeshCollider de la escena, se cocina al hacer el build y no al abrir el juego.
    /// Lo corre <c>MapBuilder.Build</c> al final y el menú SpellSimulator/Map/Preparar trozos del suelo (optim27a).
    /// </summary>
    public static class SoftGroundBake
    {
        public const string AssetPath = MapBuilder.GeneratedFolder + "/TerrainColliders.asset";

        [MenuItem("SpellSimulator/Map/Preparar trozos del suelo (optim27a)")]
        private static void FromMenu()
        {
            var terrain = GameObject.Find(BlockTerrainZone.TerrainName);
            string result = Apply(terrain);
            Debug.Log("[Suelo] " + result);
            if (terrain != null)
            {
                EditorSceneManager.MarkSceneDirty(terrain.scene);
                EditorSceneManager.SaveScene(terrain.scene);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>Arma (o rehace) los trozos del suelo <paramref name="terrain"/>. Devuelve el resumen para el log.</summary>
        public static string Apply(GameObject terrain)
        {
            if (terrain == null || terrain.GetComponent<GroundSurface>() == null) return "no hay suelo «Terrain» con GroundSurface: nada que preparar.";
            var col = terrain.GetComponent<MeshCollider>();
            Mesh src = col != null ? col.sharedMesh : null;
            if (src == null) return "el suelo no tiene MeshCollider con malla: nada que preparar.";
            if (!src.isReadable) return "la malla del suelo no se puede leer: no se preparan los trozos (el juego los arma al cargar).";

            RemoveOld(terrain);
            Vector3[] v = src.vertices;
            int[] t = src.triangles;
            SoftGroundSplit.Split(v, t, out int[] ordered, out int[] chunkStart, out int[] chunkCount);
            int nChunks = chunkCount.Length;

            // Un solo asset con una malla por trozo (la principal queda vacía: solo agrupa).
            AssetDatabase.DeleteAsset(AssetPath);
            var root = new Mesh { name = "TerrainColliders" };
            AssetDatabase.CreateAsset(root, AssetPath);

            var colliders = new MeshCollider[nChunks];
            var verts = new List<Vector3>(256);
            var idx = new List<int>(256);
            var remap = new Dictionary<int, int>(256);
            int made = 0, tris = 0;
            for (int k = 0; k < nChunks; k++)
            {
                if (chunkCount[k] == 0) continue;
                SoftGroundSplit.ChunkMesh(v, ordered, chunkStart[k], chunkCount[k], verts, idx, remap);
                var m = new Mesh { name = "TerrainCol_" + k };
                m.SetVertices(verts);
                m.SetTriangles(idx, 0);
                m.RecalculateBounds();
                AssetDatabase.AddObjectToAsset(m, root);

                var go = new GameObject(SoftGroundSplit.ColliderName(k));
                go.layer = terrain.layer;
                go.transform.SetParent(terrain.transform, false);
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMaterial = col.sharedMaterial;
                mc.sharedMesh = m;
                mc.enabled = false;   // en el editor manda el suelo entero; el juego los prende (SoftGround)
                colliders[k] = mc;
                made++;
                tris += chunkCount[k] / 3;
            }
            AssetDatabase.SaveAssets();

            var holder = terrain.GetComponent<SoftGroundColliders>();
            if (holder == null) holder = terrain.AddComponent<SoftGroundColliders>();
            holder.Set(src, SoftGroundMath.ChunksPerSide, colliders, chunkCount);
            EditorUtility.SetDirty(holder);
            return $"{made} trozos del suelo con su collider hecho ({tris} triángulos, {nChunks} lugares de {SoftGroundMath.ChunkSize:0} m), apagados hasta Play.";
        }

        /// <summary>Saca los trozos de un Build anterior (los objetos; el asset se rehace entero).</summary>
        private static void RemoveOld(GameObject terrain)
        {
            var old = new List<GameObject>();
            foreach (Transform child in terrain.transform)
                if (child.name.StartsWith("TerrainCol_")) old.Add(child.gameObject);
            foreach (var go in old) Object.DestroyImmediate(go);
        }
    }
}
