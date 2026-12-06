using UnityEditor;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Carga los datos de respuesta fisica por elemento (FISICAS_PLAN F1) en los MaterialProfile existentes, por
    /// SerializedObject (no se edita ningun .asset a mano). Idempotente: se puede correr de nuevo. En batch:
    /// <c>-executeMethod SpellSimulator.EditorTools.PhysicsProfileSetup.Apply</c>.
    /// </summary>
    public static class PhysicsProfileSetup
    {
        private const string Dir = "Assets/_Project/Data/Materials/";

        // nombre, windTorque, windShedsLeaves, dustWhenBurntAndHit, progressiveBurn
        private static readonly (string asset, float torque, bool leaves, bool dust, bool progressive)[] Rows =
        {
            ("Madera", 1f, false, true, true),
            ("Arbol", 0f, true, false, true),   // fijo al suelo: no rueda, suelta hojas
            ("Papel", 1.8f, false, false, false), // el papel lo pinta SealFeedback: sin quemado por shader
            ("Piedra", 0.15f, false, true, false),
            ("Tela", 1.4f, false, false, true),
        };

        [MenuItem("SpellSimulator/Fisicas/Aplicar perfiles F1")]
        public static void Apply()
        {
            int done = 0;
            foreach (var row in Rows)
            {
                var profile = AssetDatabase.LoadAssetAtPath<MaterialProfile>(Dir + row.asset + ".asset");
                if (profile == null) { Debug.LogWarning($"[Fisicas] Falta el perfil {row.asset}."); continue; }
                var so = new SerializedObject(profile);
                so.FindProperty("windTorque").floatValue = row.torque;
                so.FindProperty("windShedsLeaves").boolValue = row.leaves;
                so.FindProperty("dustWhenBurntAndHit").boolValue = row.dust;
                so.FindProperty("progressiveBurn").boolValue = row.progressive;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(profile);
                done++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Fisicas] Perfiles F1 aplicados: {done}/{Rows.Length}.");
        }
    }
}
