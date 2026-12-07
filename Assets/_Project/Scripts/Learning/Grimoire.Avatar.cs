using SpellSimulator.Player;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.Learning
{
    public partial class Grimoire
    {
        private const float AvatarSliderTravel = 0.152f;
        private static readonly Color AvatarBackdrop = new Color32(170, 142, 106, 255);

        private Transform avatarPicture;
        private Transform avatarPictureFrame;
        private Transform avatarPreviewPivot;
        private Transform avatarSlider;
        private Transform avatarSliderThumb;
        private GameObject avatarStage;
        private Camera avatarCamera;
        private AvatarAppearance previewAppearance;
        private Material avatarPictureMaterial;
        private Material avatarSwatchMaterial;
        private RenderTexture avatarTexture;
        private UniversalRenderPipeline.SingleCameraRequest avatarRenderRequest;
        private float avatarHeadHeight;
        private float avatarTurn;
        private bool avatarCloseUp;
        private bool avatarDragging;
        private bool avatarDragRight;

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
            EnsureButtonCapacity(8 + AvatarAppearance.Count(AvatarOption.HairColor) + AvatarAppearance.Count(AvatarOption.Tunic)
                + AvatarAppearance.Count(AvatarOption.Cape) + AvatarAppearance.Count(AvatarOption.Skin));
            if (avatarPicture != null) PlaceAvatarPreviewControls();
            var hair = AvatarOption.Hair;
            int hairIndex = AvatarAppearance.Current(hair);
            PlaceAvatarSelector(-0.067f, 0.063f, hairIndex == 0 ? "Sin pelo" : $"Pelo {hairIndex}", hair);
            PlaceAvatarPalette("Color de pelo", AvatarOption.HairColor, 0.045f, 0.128f, 0.095f, 0.019f);
            PlaceAvatarPalette("Color ropa 1", AvatarOption.Tunic, 0f, ContentWidth, 0.021f, 0.025f);
            PlaceAvatarPalette("Color ropa 2", AvatarOption.Cape, 0f, ContentWidth, -0.054f, 0.025f);
            var face = AvatarOption.Face;
            int faceIndex = AvatarAppearance.Current(face);
            PlaceAvatarSelector(-0.067f, -0.139f, faceIndex == 0 ? "Cara original" : $"Cara {faceIndex}", face);
            PlaceAvatarPalette("Tono de piel", AvatarOption.Skin, 0.045f, 0.128f, -0.126f, 0.019f);
            Place(Left, -0.064f, BarY, 0.088f, BarHeight, "Volver", ButtonSize * 0.9f, () => Go(GrimoireScreen.Pause));
        }

        private void PlaceAvatarSelector(float x, float y, string title, AvatarOption option)
        {
            const float arrowOffset = 0.033f, buttonSize = 0.020f;
            var previous = Place(Right, x - arrowOffset, y, buttonSize, buttonSize, "‹", ButtonSize, () => StepAvatarOption(option, -1));
            previous?.SetPrompt(option == AvatarOption.Hair ? "Pelo anterior" : "Cara anterior");
            Label(Right, x, y, 0.044f, 0.022f, title, SmallSize, TextAlignmentOptions.Center);
            var next = Place(Right, x + arrowOffset, y, buttonSize, buttonSize, "›", ButtonSize, () => StepAvatarOption(option, 1));
            next?.SetPrompt(option == AvatarOption.Hair ? "Pelo siguiente" : "Cara siguiente");
        }

        private void StepAvatarOption(AvatarOption option, int direction)
        {
            AvatarAppearance.Select(option, AvatarAppearance.Cycle(AvatarAppearance.Current(option), direction, AvatarAppearance.Count(option)));
            Refresh();
        }

        private void PlaceAvatarPalette(string name, AvatarOption option, float center, float width, float labelY, float size)
        {
            const int columns = 6;
            Label(Right, center, labelY, width, 0.015f, GrimoireTexts.Heading(name), SmallSize,
                option == AvatarOption.HairColor || option == AvatarOption.Skin ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
            float pitch = width / columns;
            int count = AvatarAppearance.Count(option);
            int current = AvatarAppearance.Current(option);
            for (int i = 0; i < count; i++)
            {
                int swatch = i;
                float x = center - width * 0.5f + pitch * (i % columns + 0.5f);
                float y = labelY - 0.010f - size * 0.5f - i / columns * (size + 0.002f);
                var button = Place(Right, x, y, size, size, $"{name} {i + 1}", SmallSize,
                    () => { AvatarAppearance.Select(option, swatch); Refresh(); });
                button?.SetSwatch(avatarSwatchMaterial, AvatarAppearance.Swatch(option, i), current == i);
            }
        }

        private void PlaceAvatarPreviewControls()
        {
            var slider = Place(Left, 0f, 0.126f, AvatarSliderTravel + 0.014f, 0.013f, "", SmallSize, BeginAvatarRotation);
            slider.SetPrompt("Girar personaje");
            avatarSlider = slider.transform;
            if (avatarSliderThumb == null)
            {
                avatarSliderThumb = Quad("Control de giro", avatarSlider, Vector3.zero, new Vector2(0.010f, 0.010f), avatarSwatchMaterial);
                Tint(avatarSliderThumb, new Color32(221, 182, 109, 255));
            }
            avatarSliderThumb.SetParent(avatarSlider, false);
            PositionAvatarSliderThumb();
            avatarSliderThumb.gameObject.SetActive(true);

            const float zoomSize = 0.021f;
            Place(Left, 0.078f, -0.073f, zoomSize, zoomSize, "+", ButtonSize, () => SetAvatarZoom(true)).SetPrompt("Acercar cara");
            Place(Left, 0.078f, -0.100f, zoomSize, zoomSize, "-", ButtonSize, () => SetAvatarZoom(false)).SetPrompt("Cuerpo entero");
        }

        private void BeginAvatarRotation()
        {
            avatarDragging = true;
            avatarDragRight = interactor != null && interactor.VrRayRight;
            FollowAvatarPointer();
        }

        private void UpdateAvatarRotation(bool usingTool)
        {
            if (!avatarDragging) return;
            bool held = PlatformDetector.IsVR ? input.VrTrigger(avatarDragRight) > 0.1f : usingTool;
            if (!held) avatarDragging = false;
            else FollowAvatarPointer();
        }

        private void FollowAvatarPointer()
        {
            if (viewer == null) return;
            Ray ray = PlatformDetector.IsVR && interactor != null
                ? interactor.VrPointerRay(avatarDragRight) : FocusMode.GetRay(viewer);
            var plane = new Plane(-avatarSlider.forward, avatarSlider.position);
            if (!plane.Raycast(ray, out float distance)) return;
            float localX = avatarSlider.InverseTransformPoint(ray.GetPoint(distance)).x;
            float turn = GrimoireMath.AvatarTurn(localX, AvatarSliderTravel);
            if (Mathf.Approximately(avatarTurn, turn)) return;
            avatarTurn = turn;
            PositionAvatarSliderThumb();
            RenderAvatarPreview(false);
        }

        private void PositionAvatarSliderThumb()
        {
            avatarSliderThumb.localPosition = new Vector3((avatarTurn - 0.5f) * AvatarSliderTravel, 0f, -0.006f);
        }

        private void SetAvatarZoom(bool closeUp)
        {
            if (avatarCloseUp == closeUp) return;
            avatarCloseUp = closeUp;
            RenderAvatarPreview(false);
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
            previewAppearance.Apply();
            RenderAvatarPreview(portrait);
            avatarPictureFrame.gameObject.SetActive(true);
            avatarPicture.gameObject.SetActive(true);
        }

        private void RenderAvatarPreview(bool portrait)
        {
            avatarStage.SetActive(true);
            avatarPreviewPivot.localRotation = Quaternion.Euler(0f, portrait ? 0f : avatarTurn * 360f, 0f);
            bool closeUp = !portrait && avatarCloseUp;
            float aimHeight = portrait ? 1.01f : closeUp ? 1.07f : 0.68f;
            Vector3 center = avatarStage.transform.position + Vector3.up * avatarHeadHeight * aimHeight;
            avatarCamera.transform.position = center + new Vector3(0.72f, 0.12f, 4f);
            avatarCamera.transform.LookAt(center);
            avatarCamera.orthographicSize = avatarHeadHeight * (portrait ? 0.34f : closeUp ? 0.28f : 0.79f);
            if (RenderPipeline.SupportsRenderRequest(avatarCamera, avatarRenderRequest))
                RenderPipeline.SubmitRenderRequest(avatarCamera, avatarRenderRequest);
            else
                avatarCamera.Render();
            avatarStage.SetActive(false);
        }

        private bool BuildAvatarPreview()
        {
            var avatar = FindFirstObjectByType<PlayerAvatar>();
            int layer = LayerMask.NameToLayer(PlayerAvatar.VisualLayer);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (avatar == null || layer < 0 || shader == null) return false;

            avatarStage = new GameObject("Escenario de retrato");
            avatarStage.transform.position = new Vector3(0f, -1000f, 0f);
            avatarPreviewPivot = new GameObject("Giro del personaje").transform;
            avatarPreviewPivot.SetParent(avatarStage.transform, false);
            previewAppearance = avatar.CreatePreview(avatarPreviewPivot, out avatarHeadHeight);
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
            avatarCamera.backgroundColor = AvatarBackdrop;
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
            avatarDragging = false;
            if (avatarSliderThumb != null) avatarSliderThumb.gameObject.SetActive(false);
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
