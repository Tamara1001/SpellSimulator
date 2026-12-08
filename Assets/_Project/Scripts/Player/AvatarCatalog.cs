using System;
using UnityEngine;

namespace SpellSimulator.Player
{
    public sealed class AvatarCatalog : ScriptableObject
    {
        [SerializeField] private GameObject[] hair = Array.Empty<GameObject>();
        [SerializeField] private Texture2D[] faces = Array.Empty<Texture2D>();
        [SerializeField] private Material hairMaterial;

        internal static AvatarCatalog Load() => Resources.Load<AvatarCatalog>("Avatar/Catalog");
        internal int HairCount => hair.Length;
        internal int FaceCount => faces.Length;
        internal Material HairMaterial => hairMaterial;
        internal GameObject Hair(int index) => index > 0 && index <= hair.Length ? hair[index - 1] : null;
        internal Texture2D Face(int index) => index > 0 && index <= faces.Length ? faces[index - 1] : null;
    }
}
