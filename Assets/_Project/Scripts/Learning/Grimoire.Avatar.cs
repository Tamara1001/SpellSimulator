using SpellSimulator.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.Learning
{
    public partial class Grimoire
    {
        private Transform avatarPicture;
        private Transform avatarPictureFrame;
        private GameObject avatarStage;
        private Camera avatarCamera;
        private AvatarAppearance previewAppearance;
        private Material avatarPictureMaterial;
        private Material avatarSwatchMaterial;
        private RenderTexture avatarTexture;
        private UniversalRenderPipeline.SingleCameraRequest avatarRenderRequest;
        private float avatarHeadHeight;

        private void PlaceAvatarEntry()
        {
            DrawAvatarPreview(Right, -0.064f, -0.103f, 0.078f, 0.104f, true);
            Place(Right, 0.043f, -0.103f, 0.124f, 0.035f, "Personalizar personaje",
                ButtonSize * 0.86f, () => Go(GrimoireScreen.Character));
        }

        private void ShowCharacter()
        {
            SetTitle(Right, "Personalizar");
            DrawAvatarPreview(Left, 0f, 0.012f, 0.196f, 0.2613f, false);
            EnsureButtonCapacity(38);
            var hair = AvatarOption.Hair;
            PlaceAvatarSelector(-0.053f, 0.061f, AvatarAppearance.Current(hair) == 0 ? "Sin pelo" : $"Pelo {AvatarAppearance.Current(hair)}", hair);
            PlaceAvatarPalette("Color de pelo", AvatarOption.HairColor, 0.060f, 0.104f, 0.095f, 4);
            PlaceAvatarPalette("Color ropa 1", AvatarOption.Tunic, 0f, ContentWidth, 0.021f, 6);
            PlaceAvatarPalette("Color ropa 2", AvatarOption.Cape, 0f, ContentWidth, -0.054f, 6);
            var face = AvatarOption.Face;
            PlaceAvatarSelector(0f, -0.141f, AvatarAppearance.Current(face) == 0 ? "Cara original" : $"Cara {AvatarAppearance.Current(face)}", face);
            Place(Left, -0.064f, BarY, 0.088f, BarHeight, "Volver", ButtonSize * 0.9f, () => Go(GrimoireScreen.Pause));
        }

        private void PlaceAvatarSelector(float x, float y, string title, AvatarOption option)
        {
            bool compact = option == AvatarOption.Hair;
            float arrowOffset = compact ? 0.047f : 0.083f;
            float buttonWidth = compact ? 0.023f : 0.034f;
            var previous = Place(Right, x - arrowOffset, y, buttonWidth, 0.031f, "‹", ButtonSize * 1.25f, () => StepAvatarOption(option, -1));
            previous?.SetPrompt(option == AvatarOption.Hair ? "Pelo anterior" : "Cara anterior");
            Label(Right, x, y, compact ? 0.068f : 0.12f, 0.031f, title, ButtonSize, TextAlignmentOptions.Center);
            var next = Place(Right, x + arrowOffset, y, buttonWidth, 0.031f, "›", ButtonSize * 1.25f, () => StepAvatarOption(option, 1));
            next?.SetPrompt(option == AvatarOption.Hair ? "Pelo siguiente" : "Cara siguiente");
        }

        private void StepAvatarOption(AvatarOption option, int direction)
        {
            AvatarAppearance.Select(option, AvatarAppearance.Cycle(AvatarAppearance.Current(option), direction, AvatarAppearance.Count(option)));
            Refresh();
        }

        private void PlaceAvatarPalette(string name, AvatarOption option, float center, float width, float labelY, int columns)
        {
            Label(Right, center, labelY, width, 0.019f, GrimoireTexts.Heading(name), SmallSize,
                option == AvatarOption.HairColor ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
            float pitch = width / columns;
            float size = option == AvatarOption.HairColor ? 0.021f : 0.025f;
            for (int i = 0; i < AvatarAppearance.Count(option); i++)
            {
                int swatch = i;
                float x = center - width * 0.5f + pitch * (i % columns + 0.5f);
                float y = labelY - 0.022f - i / columns * 0.026f;
                var button = Place(Right, x, y, size, size, $"{name} {i + 1}", SmallSize,
                    () => { AvatarAppearance.Select(option, swatch); Refresh(); });
                button?.SetSwatch(avatarSwatchMaterial, AvatarAppearance.Swatch(option, i), AvatarAppearance.Current(option) == i);
            }
        }

        private void DrawAvatarPreview(int page, float x, float y, float width, float height, bool portrait)
        {
            if (avatarPicture == null && !BuildAvatarPreview()) return;
            avatarPictureFrame.SetParent(pages[page], false);
            avatarPictureFrame.localPosition = new Vector3(x, y, -0.0007f);
            avatarPictureFrame.localScale = new Vector3(width + 0.004f, height + 0.004f, 1f);
            avatarPicture.SetParent(pages[page], false);
            avatarPicture.localPosition = new Vector3(x, y, -0.001f);
            avatarPicture.localScale = new Vector3(width, height, 1f);

            avatarStage.SetActive(true);
            Vector3 center = avatarStage.transform.position + Vector3.up * avatarHeadHeight * (portrait ? 1.01f : 0.68f);
            avatarCamera.transform.position = center + new Vector3(0.72f, 0.12f, 4f);
            avatarCamera.transform.LookAt(center);
            avatarCamera.orthographicSize = avatarHeadHeight * (portrait ? 0.34f : 0.75f);
            previewAppearance.Apply();
            if (RenderPipeline.SupportsRenderRequest(avatarCamera, avatarRenderRequest))
                RenderPipeline.SubmitRenderRequest(avatarCamera, avatarRenderRequest);
            else
                avatarCamera.Render();
            avatarStage.SetActive(false);
            avatarPictureFrame.gameObject.SetActive(true);
            avatarPicture.gameObject.SetActive(true);
        }

        private bool BuildAvatarPreview()
        {
            var avatar = FindFirstObjectByType<PlayerAvatar>();
            int layer = LayerMask.NameToLayer(PlayerAvatar.VisualLayer);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (avatar == null || layer < 0 || shader == null) return false;

            avatarStage = new GameObject("Escenario de retrato");
            avatarStage.transform.position = new Vector3(0f, -1000f, 0f);
            previewAppearance = avatar.CreatePreview(avatarStage.transform, out avatarHeadHeight);
            if (previewAppearance == null)
            {
                Destroy(avatarStage);
                avatarStage = null;
                return false;
            }

            avatarTexture = new RenderTexture(384, 512, 24, RenderTextureFormat.ARGB32)
            {
                name = "Retrato del grimorio", antiAliasing = 1, wrapMode = TextureWrapMode.Clamp
            };
            var cameraObject = new GameObject("Cámara de retrato");
            cameraObject.transform.SetParent(avatarStage.transform, false);
            avatarCamera = cameraObject.AddComponent<Camera>();
            avatarCamera.enabled = false;
            avatarCamera.orthographic = true;
            avatarCamera.aspect = 0.75f;
            avatarCamera.nearClipPlane = 0.05f;
            avatarCamera.farClipPlane = 8f;
            avatarCamera.cullingMask = 1 << layer;
            avatarCamera.clearFlags = CameraClearFlags.SolidColor;
            avatarCamera.backgroundColor = new Color(0.046f, 0.040f, 0.075f);
            avatarCamera.targetTexture = avatarTexture;
            var data = avatarCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.allowXRRendering = false;
            avatarRenderRequest = new UniversalRenderPipeline.SingleCameraRequest { destination = avatarTexture };

            AddPortraitLight(new Vector3(2f, 3.4f, 2.2f), new Color(1f, 0.88f, 0.72f), 3f, layer);
            AddPortraitLight(new Vector3(-2f, 1.7f, 1.9f), new Color(0.71f, 0.81f, 1f), 2f, layer);
            avatarPictureMaterial = new Material(shader) { name = "Imagen del retrato", mainTexture = avatarTexture };
            avatarSwatchMaterial = new Material(shader) { name = "Muestra de color" };
            avatarPictureFrame = Quad("Marco de retrato", root, Vector3.zero, Vector2.one, goldMaterial);
            avatarPicture = Quad("Imagen del personaje", root, Vector3.zero, Vector2.one, avatarPictureMaterial);
            return true;
        }

        private void AddPortraitLight(Vector3 local, Color color, float intensity, int layer)
        {
            var holder = new GameObject("Luz de retrato");
            holder.transform.SetParent(avatarStage.transform, false);
            holder.transform.localPosition = local;
            var light = holder.AddComponent<Light>();
            light.type = LightType.Point;
            light.intensity = intensity;
            light.color = color;
            light.range = 6f;
            light.cullingMask = 1 << layer;
        }

        private void HideAvatarPreview()
        {
            if (avatarPicture == null) return;
            avatarPicture.gameObject.SetActive(false);
            avatarPictureFrame.gameObject.SetActive(false);
        }

        private void DestroyAvatarPreview()
        {
            if (avatarStage != null) Destroy(avatarStage);
            if (avatarTexture != null)
            {
                avatarTexture.Release();
                Destroy(avatarTexture);
            }
            if (avatarPictureMaterial != null) Destroy(avatarPictureMaterial);
            if (avatarSwatchMaterial != null) Destroy(avatarSwatchMaterial);
        }
    }
}
