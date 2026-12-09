using System.IO;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Capturas del cinturón de VR nuevo (cinturon21) para que Tamara vea el modelo sin entrar al visor. Arma el
    /// <see cref="VrBeltVisual"/> suelto en el cielo (lejos del mapa), lo fotografía desde los ojos (de pie y sentada), de frente y
    /// de costado, más un primer plano de las fundas desde los ojos, y lo borra. Funciona en edición y en Play. Salida: <c>Docs/Capturas/cinturon22/*.png</c> (las de cinturon21 y 21b quedan para comparar). Desde cinturon22 las fundas 1 y 2
    /// tienen objetos de ejemplo (una varita y un sello hechos con primitivas), para ver la maqueta 3D en la etiqueta.
    /// </summary>
    public static class HarnessBeltCapture
    {
        private const string Folder = "Docs/Capturas/cinturon22";

        [MenuItem("SpellSimulator/Harness/Capturas del cinturón VR (cinturon22)")]
        public static void CaptureAll()
        {
            Directory.CreateDirectory(Folder);
            Vector3 waist = new Vector3(0f, 320f, 0f);
            float standingDrop = VrBeltMath.StandingDrop(1.75f);
            Shoot("de_pie", waist, VrBeltMath.Radius, standingDrop);
            Shoot("sentada", waist, VrBeltMath.SeatedRadius, VrBeltMath.SeatedDrop);
            AssetDatabase.Refresh();
            Debug.Log("[Cinturon22] capturas en " + Folder);
        }

        private static void Shoot(string posture, Vector3 waist, float reach, float drop)
        {
            var visual = new VrBeltVisual(reach);
            GameObject wand = SampleItem("Varita", PrimitiveType.Cylinder, new Vector3(0.025f, 0.16f, 0.025f), new Color(0.55f, 0.36f, 0.2f));
            GameObject stamp = SampleItem("Sello", PrimitiveType.Cube, new Vector3(0.07f, 0.09f, 0.07f), new Color(0.3f, 0.45f, 0.7f));
            try
            {
                visual.SetModel(0, wand);
                visual.SetModel(1, stamp);
                visual.Models[1].SetActive(false); // la 2 está en la mano: sin maqueta, miniatura apagada
                visual.Root.position = waist;
                // Estado de ejemplo: la funda 1 resaltada, la 2 con la herramienta en la mano (miniatura apagada), la 3 vacía;
                // frascos lleno, a medias y casi vacío.
                visual.HoverRings[0].SetActive(true);
                visual.Pouches[0].sharedMaterial.color = Color.Lerp(VrBeltVisual.Leather, Color.white, 0.4f);
                visual.Pouches[1].sharedMaterial.color = VrBeltVisual.Leather;
                visual.Pouches[2].sharedMaterial.color = VrBeltVisual.Leather;
                visual.IconMaterials[1].color = new Color(1f, 1f, 1f, 0.3f);
                visual.Icons[0].SetActive(false); // con maqueta no va la miniatura
                visual.Icons[2].SetActive(false);
                float[] levels = { 1f, 0.55f, 0.15f };
                for (int k = 0; k < VrBeltVisual.InkKinds; k++) visual.SetFlask(k, levels[k], InkKindInfo.Color((InkKind)k));

                Vector3 eyes = waist + new Vector3(0f, drop, -VrBeltMath.NeckBack * 0.2f);
                HarnessCapture.Capture($"{Folder}/{posture}_ojos.png", eyes, waist + new Vector3(0f, 0f, reach * 0.8f), 1280, 960, 85f);
                HarnessCapture.Capture($"{Folder}/{posture}_frente.png", waist + new Vector3(0.15f, 0.25f, 1.0f), waist + new Vector3(0f, -0.03f, 0.1f), 1280, 960, 45f);
                // Primer plano de las tres fundas como se ven al bajar la vista (desde adentro y arriba).
                Vector3 pouches = waist + new Vector3(0f, -0.05f, reach);
                HarnessCapture.Capture($"{Folder}/{posture}_fundas.png", pouches + new Vector3(0f, 0.3f, -0.17f), pouches, 1280, 960, 60f);
                HarnessCapture.Capture($"{Folder}/{posture}_costado.png", waist + new Vector3(0.95f, 0.35f, 0.35f), waist + new Vector3(0.15f, -0.02f, 0.1f), 1280, 960, 45f);
            }
            finally
            {
                visual.Destroy();
                foreach (GameObject sample in new[] { wand, stamp })
                {
                    Object.DestroyImmediate(sample.GetComponent<Renderer>().sharedMaterial);
                    Object.DestroyImmediate(sample);
                }
            }
        }

        /// <summary>Objeto de ejemplo para las capturas: una primitiva con material de runtime, lejos de todo.</summary>
        private static GameObject SampleItem(string name, PrimitiveType type, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = new Vector3(0f, -700f, 0f);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = RuntimeMaterials.Lit(color, name);
            return go;
        }
    }
}
