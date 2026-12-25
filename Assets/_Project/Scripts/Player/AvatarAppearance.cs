using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    internal enum AvatarOption { Hair, Face, HairColor, Tunic, Cape, Skin }

    /// <summary>
    /// Opciones cosméticas del perfil local y su aplicación. El cuerpo liviano lleva la ropa y la piel en una textura de paleta
    /// (<see cref="AvatarPalette"/>); en los modelos con un material por color (el sombrerito del Brushbuddy) se pinta cada ranura.
    /// </summary>
    internal sealed class AvatarAppearance
    {
        internal static event Action Changed;
        private static AvatarCatalog catalog;
        private static AvatarCatalog Catalog => catalog != null ? catalog : catalog = AvatarCatalog.Load();
        internal const int DefaultSkin = 2;
        // Aspecto de fábrica (Tamara, 2026-12-14): pelo negro y corto, y los colores de los aprendices de Witch Hat Atelier
        // (vestido crema, capa y sombrero verde azulado). Orden de AvatarOption: pelo, cara, color de pelo, túnica, capa, piel.
        private static readonly int[] Defaults = { 1, 0, 6, 0, 1, DefaultSkin };
        private static readonly string[] Keys =
            { "Avatar.Hair", "Avatar.Face", "Avatar.HairColor", "Avatar.Tunic", "Avatar.Cape", "Avatar.Skin" };
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        private static readonly Color32[] HairColors =
        {
            new(102, 81, 110, 255), new(74, 65, 65, 255), new(150, 100, 72, 255), new(213, 190, 121, 255),
            new(212, 214, 218, 255), new(70, 77, 102, 255), new(26, 23, 34, 255), new(177, 86, 52, 255),
            new(223, 254, 138, 255), new(255, 195, 181, 255), new(166, 226, 239, 255), new(224, 29, 75, 255)
        };

        private static readonly Color32[] TunicColors =
        {
            new(237, 223, 194, 255), new(197, 184, 209, 255), new(201, 211, 178, 255), new(217, 173, 173, 255),
            new(121, 125, 145, 255), new(65, 67, 74, 255), new(233, 193, 142, 255), new(181, 209, 209, 255),
            new(159, 193, 162, 255), new(184, 193, 128, 255), new(166, 183, 209, 255), new(119, 111, 105, 255)
        };

        private static readonly Color32[] CapeColors =
        {
            new(99, 122, 156, 255), new(67, 138, 134, 255), new(148, 107, 162, 255), new(166, 91, 96, 255),
            new(120, 141, 87, 255), new(67, 67, 76, 255), new(70, 47, 95, 255), new(134, 51, 71, 255),
            new(163, 103, 55, 255), new(181, 146, 66, 255), new(86, 117, 128, 255), new(66, 81, 117, 255)
        };

        private static readonly Color32[] SkinColors =
        {
            new(241, 221, 203, 255), new(236, 195, 156, 255), new(222, 170, 128, 255),
            new(173, 132, 89, 255), new(131, 68, 32, 255), new(83, 64, 55, 255)
        };

        private readonly List<(Renderer renderer, int index, Material material, AvatarOption option, float tone)> slots = new();
        private readonly List<Renderer> paletteRenderers = new();
        private readonly MaterialPropertyBlock block = new();
        private readonly Transform hairMount;
        private GameObject hairObject;
        private Renderer[] hairRenderers = Array.Empty<Renderer>();
        private int shownHair = -1;
        // Aspecto de otro jugador (llega por red); null = el perfil local (PlayerPrefs).
        private int[] remoteLook;

        internal AvatarAppearance(Transform model, Transform hairMount)
        {
            this.hairMount = hairMount;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                string part = PlayerAvatar.RigNodeName(renderer.name);
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (material == null) continue;
                    string name = material.name;
                    if (name == AvatarPalette.MaterialName)
                        paletteRenderers.Add(renderer);
                    else if (name == "Avatar_Face")
                        slots.Add((renderer, i, material, AvatarOption.Face, 1f));
                    else if (name.EndsWith("_Skin", StringComparison.Ordinal))
                        slots.Add((renderer, i, material, AvatarOption.Skin, 1f));
                    else if (name.EndsWith("_Cape", StringComparison.Ordinal) || name.EndsWith("_Hat", StringComparison.Ordinal)
                        || name.EndsWith("_Lining", StringComparison.Ordinal)
                        || (part == "Mantle" && name.EndsWith("_Tunic", StringComparison.Ordinal)))
                        slots.Add((renderer, i, material, AvatarOption.Cape, name.EndsWith("_Lining", StringComparison.Ordinal) ? AvatarPalette.LiningTone : 1f));
                    else if (part != "Hat" && (name.EndsWith("_Tunic", StringComparison.Ordinal)
                        || name.EndsWith("_Cuff", StringComparison.Ordinal)))
                        slots.Add((renderer, i, material, AvatarOption.Tunic, name.EndsWith("_Cuff", StringComparison.Ordinal) ? AvatarPalette.CuffTone : 1f));
                }
            }
        }

        internal static int Count(AvatarOption option)
        {
            switch (option)
            {
                case AvatarOption.Hair: return (Catalog?.HairCount ?? 0) + 1;
                case AvatarOption.Face: return (Catalog?.FaceCount ?? 0) + 1;
                default: return Palette(option).Length;
            }
        }

        internal static int Current(AvatarOption option) =>
            Mathf.Clamp(PlayerPrefs.GetInt(Keys[(int)option], Default(option)), 0, Count(option) - 1);

        internal static int Default(AvatarOption option) => Defaults[(int)option];

        internal static int Cycle(int current, int direction, int count) =>
            count > 0 ? ((current + direction) % count + count) % count : 0;

        internal static void Select(AvatarOption option, int index)
        {
            int next = Mathf.Clamp(index, 0, Count(option) - 1);
            if (Current(option) == next) return;
            PlayerPrefs.SetInt(Keys[(int)option], next);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        private static Color32[] Palette(AvatarOption option) => option switch
        {
            AvatarOption.HairColor => HairColors,
            AvatarOption.Tunic => TunicColors,
            AvatarOption.Skin => SkinColors,
            _ => CapeColors
        };

        internal static Color Swatch(AvatarOption option, int index) => Palette(option)[index];

        /// <summary>Las 6 opciones del perfil local, en el orden de <see cref="AvatarOption"/> (para mandarlas por red).</summary>
        internal static int[] LocalLook()
        {
            var look = new int[6];
            for (int i = 0; i < look.Length; i++) look[i] = Current((AvatarOption)i);
            return look;
        }

        /// <summary>Usa el aspecto de otro jugador en vez del perfil local y lo aplica. Los índices fuera de rango se recortan.</summary>
        internal void ApplyLook(int[] look)
        {
            remoteLook = look != null && look.Length >= 6 ? (int[])look.Clone() : null;
            Apply();
        }

        private int Value(AvatarOption option) =>
            remoteLook == null ? Current(option) : Mathf.Clamp(remoteLook[(int)option], 0, Mathf.Max(0, Count(option) - 1));

        internal void Apply()
        {
            int face = Value(AvatarOption.Face);
            int tunic = Value(AvatarOption.Tunic);
            int cape = Value(AvatarOption.Cape);
            int skin = Value(AvatarOption.Skin);
            foreach (Renderer renderer in paletteRenderers)
            {
                renderer.GetPropertyBlock(block, 0);
                block.SetTexture(BaseMap, AvatarPalette.Texture(tunic, cape, skin));
                renderer.SetPropertyBlock(block, 0);
            }
            Texture2D texture = Catalog?.Face(face);
            foreach (var slot in slots)
            {
                slot.renderer.GetPropertyBlock(block, slot.index);
                if (slot.option == AvatarOption.Face)
                {
                    Texture map = texture != null ? texture : slot.material.GetTexture(BaseMap);
                    if (map != null) block.SetTexture(BaseMap, map);
                    else block.Clear();
                }
                else
                {
                    int index = slot.option switch
                    {
                        AvatarOption.Skin => skin,
                        AvatarOption.Tunic => tunic,
                        _ => cape
                    };
                    Color tint = index == 0 && slot.option != AvatarOption.Skin
                        ? slot.material.GetColor(BaseColor) : Swatch(slot.option, index) * slot.tone;
                    tint.a = 1f;
                    block.SetColor(BaseColor, tint);
                }
                slot.renderer.SetPropertyBlock(block, slot.index);
            }
            ApplyHair();
            World.MirrorSubjects.Touch(); // avatar23: el espejo se pone al día en este mismo cuadro
        }

        private void ApplyHair()
        {
            if (hairMount == null) return;
            int selected = Value(AvatarOption.Hair);
            if (shownHair != selected)
            {
                shownHair = selected;
                if (hairObject != null)
                {
                    hairObject.SetActive(false);
                    UnityEngine.Object.Destroy(hairObject);
                }
                GameObject hair = Catalog?.Hair(selected);
                hairObject = hair != null ? UnityEngine.Object.Instantiate(hair, hairMount, false) : null;
                hairRenderers = hairObject != null ? hairObject.GetComponentsInChildren<Renderer>(true) : Array.Empty<Renderer>();
                if (hairObject != null)
                {
                    // La raíz del FBX trae su giro de conversión. HairMount ya lo aporta.
                    hairObject.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                    hairObject.transform.localScale = Vector3.one;
                    foreach (Transform node in hairObject.GetComponentsInChildren<Transform>(true))
                        node.gameObject.layer = hairMount.gameObject.layer;
                    Material material = Catalog.HairMaterial;
                    if (material != null)
                        foreach (Renderer renderer in hairRenderers)
                        {
                            Material[] materials = renderer.sharedMaterials;
                            if (materials.Length == 0) materials = new Material[1];
                            Array.Fill(materials, material);
                            renderer.sharedMaterials = materials;
                        }
                }
            }

            int color = Value(AvatarOption.HairColor);
            foreach (Renderer renderer in hairRenderers)
            {
                renderer.GetPropertyBlock(block);
                block.SetColor(BaseColor, Swatch(AvatarOption.HairColor, color));
                renderer.SetPropertyBlock(block);
            }
        }
    }
}
