using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace AetherRift
{
    /// <summary>Runtime pre-match selection screen for one of the ten original heroes and six AI difficulties.</summary>
    public sealed class AetherHeroSelectionScreen : MonoBehaviour
    {
        private const int PreviewLayer = 29;
        private AetherHeroDefinition[] roster;
        private AetherDifficulty difficulty;
        private int selectedIndex;
        private Action<AetherHeroDefinition, AetherDifficulty> onConfirmed;
        private Text detailsText;
        private Text titleText;
        private Text difficultyText;
        private RawImage previewImage;
        private Text previewFallbackText;
        private Button[] heroButtons;
        private Button[] difficultyButtons;
        private GameObject previewStage;
        private GameObject previewModel;
        private Transform previewPivot;
        private Camera previewCamera;
        private RenderTexture previewTexture;
        private Material previewBodyMaterial;
        private Material previewGlowMaterial;
        private bool confirmed;

        public static AetherHeroSelectionScreen Show(Transform parent, AetherHeroDefinition[] heroes,
            AetherDifficulty initialDifficulty, Action<AetherHeroDefinition, AetherDifficulty> callback)
        {
            GameObject screenObject = new GameObject("AETHER RIFT | HERO SELECT SCREEN");
            if (parent != null) screenObject.transform.SetParent(parent, false);
            AetherHeroSelectionScreen screen = screenObject.AddComponent<AetherHeroSelectionScreen>();
            screen.Initialize(heroes, initialDifficulty, callback);
            return screen;
        }

        private void Initialize(AetherHeroDefinition[] heroes, AetherDifficulty initialDifficulty,
            Action<AetherHeroDefinition, AetherDifficulty> callback)
        {
            roster = heroes ?? new AetherHeroDefinition[0];
            difficulty = initialDifficulty;
            onConfirmed = callback;
            selectedIndex = FindFirstValidHero();
            EnsureEventSystem();
            BuildUI();
            RefreshSelection();
        }

        private int FindFirstValidHero()
        {
            for (int i = 0; i < roster.Length; i++) if (roster[i] != null) return i;
            return -1;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject eventRoot = new GameObject("AETHER RIFT | UI EVENT SYSTEM");
            eventRoot.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule module = eventRoot.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
#elif ENABLE_LEGACY_INPUT_MANAGER
            eventRoot.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildUI()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();

            RectTransform canvasRect = GetComponent<RectTransform>();
            if (canvasRect == null) canvasRect = gameObject.AddComponent<RectTransform>();
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;
            Image background = gameObject.AddComponent<Image>();
            background.color = new Color(0.018f, 0.035f, 0.065f, 0.985f);
            background.raycastTarget = true;

            RectTransform root = CreateRect("SAFE AREA CONTENT", canvasRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<AetherSafeAreaFitter>();

            CreateText("TITLE", root, "AETHER RIFT  |  CHOOSE YOUR HERO", 38, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(1050f, 72f), new Vector2(0f, -42f), new Color(0.9f, 0.78f, 0.42f));
            CreateText("SUBTITLE", root, "OFFLINE 5v5  •  ONE HERO + FOUR ALLIES VS FIVE AI OPPONENTS", 18,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(1100f, 34f), new Vector2(0f, -92f), new Color(0.64f, 0.76f, 0.86f));

            CreatePanel("HERO DETAILS PANEL", root, new Vector2(0f, 0.55f), new Vector2(0.5f, 0.86f),
                new Vector2(0f, 0.5f), new Vector2(-40f, 0f), new Vector2(24f, 0f), new Color(0.035f, 0.075f, 0.12f, 0.94f));
            detailsText = CreateText("HERO DETAILS", root, "Select a hero", 23, TextAnchor.UpperLeft,
                new Vector2(0f, 0.56f), new Vector2(0.5f, 0.84f), new Vector2(0f, 1f),
                new Vector2(-90f, -30f), new Vector2(55f, -15f), Color.white);
            titleText = detailsText;

            CreatePanel("3D HERO PREVIEW PANEL", root, new Vector2(0.57f, 0.48f), new Vector2(0.96f, 0.87f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0.025f, 0.055f, 0.09f, 0.95f));
            RectTransform previewRect = CreateRect("HERO LIVE PREVIEW", root, new Vector2(0.59f, 0.50f), new Vector2(0.94f, 0.85f),
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            previewImage = previewRect.gameObject.AddComponent<RawImage>();
            previewImage.color = Color.white;
            previewImage.raycastTarget = false;
            previewFallbackText = CreateText("PREVIEW STATUS", root, "3D PREVIEW", 17, TextAnchor.LowerCenter,
                new Vector2(0.59f, 0.49f), new Vector2(0.94f, 0.54f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, 10f), new Color(0.72f, 0.83f, 0.92f));

            CreateText("DIFFICULTY LABEL", root, "AI DIFFICULTY", 18, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.41f), new Vector2(0f, 0.41f), new Vector2(0f, 0.5f),
                new Vector2(250f, 38f), new Vector2(28f, 0f), new Color(0.9f, 0.78f, 0.42f));
            difficultyButtons = new Button[6];
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                int index = i;
                float x = -440f + i * 176f;
                difficultyButtons[i] = CreateButton("DIFFICULTY " + i, root,
                    new Vector2(0.5f, 0.41f), new Vector2(0.5f, 0.41f), new Vector2(0.5f, 0.5f),
                    new Vector2(160f, 48f), new Vector2(x, 0f), AetherGameConfig.DifficultyNames[i],
                    new Color(0.13f, 0.22f, 0.32f), delegate { difficulty = (AetherDifficulty)index; RefreshSelection(); });
            }
            difficultyText = CreateText("DIFFICULTY DESCRIPTION", root, "Difficulty changes opponent decision speed and response quality.",
                15, TextAnchor.MiddleLeft, new Vector2(0f, 0.355f), new Vector2(0.52f, 0.355f), new Vector2(0f, 0.5f),
                new Vector2(-40f, 34f), new Vector2(28f, 0f), new Color(0.66f, 0.75f, 0.84f));

            heroButtons = new Button[roster.Length];
            for (int i = 0; i < roster.Length; i++)
            {
                int index = i;
                int column = i % 5;
                int row = i / 5;
                float x = -760f + column * 380f;
                float y = row == 0 ? -310f : -425f;
                string label = roster[i] != null ? roster[i].displayName + "\n" + roster[i].role : "UNAVAILABLE";
                heroButtons[i] = CreateButton("HERO CARD " + i, root,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(350f, 100f), new Vector2(x, y), label,
                    new Color(0.08f, 0.16f, 0.24f), delegate { SelectHero(index); });
                heroButtons[i].interactable = roster[i] != null;
            }

            CreateButton("CONFIRM HERO", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(230f, 52f), new Vector2(0f, 5f), "LOCK HERO  |  START", new Color(0.53f, 0.31f, 0.1f), ConfirmSelection);
        }

        private void SelectHero(int index)
        {
            if (index < 0 || index >= roster.Length || roster[index] == null) return;
            selectedIndex = index;
            RefreshSelection();
        }

        private void RefreshSelection()
        {
            if (selectedIndex < 0 || selectedIndex >= roster.Length || roster[selectedIndex] == null)
            {
                if (detailsText != null) detailsText.text = "NO HERO DATA FOUND\nRun: Aether Rift / 03 - Generate Original Hero Catalog";
                return;
            }

            AetherHeroDefinition hero = roster[selectedIndex];
            if (detailsText != null)
            {
                string skillSummary = string.Empty;
                if (hero.activeAbilities != null)
                {
                    for (int slot = 0; slot < hero.activeAbilities.Length; slot++)
                    {
                        AetherAbilityDefinition skill = hero.activeAbilities[slot];
                        if (skill != null) skillSummary += "\n" + (slot == 3 ? "ULTIMATE  " : "SKILL " + (slot + 1) + "   ") + skill.displayName;
                    }
                }
                string passiveSummary = hero.passiveAbility != null ? "\nPASSIVE  " + hero.passiveAbility.displayName : string.Empty;
                detailsText.fontSize = 19;
                detailsText.text = hero.displayName + "\n" + hero.role.ToString().ToUpperInvariant() + "\n\n" +
                    hero.lore + "\n\nHEALTH " + Mathf.RoundToInt(hero.maxHealth) +
                    "   ARCANE " + Mathf.RoundToInt(hero.arcanePower) +
                    "   RESILIENCE " + Mathf.RoundToInt(hero.resilience) +
                    "\nMOVE SPEED " + hero.baseMoveSpeed.ToString("0.0") + skillSummary + passiveSummary;
            }
            for (int i = 0; i < heroButtons.Length; i++)
            {
                if (heroButtons[i] == null) continue;
                Image image = heroButtons[i].GetComponent<Image>();
                if (image != null) image.color = i == selectedIndex
                    ? new Color(0.42f, 0.28f, 0.12f, 0.98f)
                    : new Color(0.08f, 0.16f, 0.24f, 0.96f);
            }
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                if (difficultyButtons[i] == null) continue;
                Image image = difficultyButtons[i].GetComponent<Image>();
                if (image != null) image.color = i == (int)difficulty
                    ? new Color(0.20f, 0.42f, 0.55f, 1f)
                    : new Color(0.13f, 0.22f, 0.32f, 1f);
            }
            if (difficultyText != null)
                difficultyText.text = "Selected: " + AetherGameConfig.DifficultyNames[(int)difficulty] +
                    "  |  AI tuning: " + Mathf.RoundToInt(AetherGameConfig.GetAIFactor(difficulty) * 100f) + "%";
            RefreshPreview(hero);
        }

        private void RefreshPreview(AetherHeroDefinition hero)
        {
            ClearPreviewModel();
            if (previewStage == null) BuildPreviewStage();
            if (previewStage == null) return;

            previewPivot = new GameObject("Selected Hero Preview Pivot").transform;
            previewPivot.SetParent(previewStage.transform, false);
            if (hero.modelPrefab != null)
            {
                previewModel = Instantiate(hero.modelPrefab, previewPivot, false);
                previewModel.transform.localPosition = Vector3.zero;
                previewModel.transform.localRotation = Quaternion.identity;
                previewModel.transform.localScale = Vector3.one * hero.modelScale;
                Animator previewAnimator = previewModel.GetComponentInChildren<Animator>(true);
                if (previewAnimator != null) previewAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
                previewFallbackText.text = "LIVE 3D MODEL  |  " + hero.displayName;
            }
            else
            {
                previewBodyMaterial = CreatePreviewMaterial(new Color(0.15f, 0.3f, 0.48f));
                previewGlowMaterial = CreatePreviewMaterial(RoleColor(hero.role));
                previewModel = AetherHeroPlaceholder.Create(previewPivot, hero.displayName,
                    Vector3.zero, previewBodyMaterial, previewGlowMaterial, true);
                previewFallbackText.text = "3D PROXY PREVIEW  |  FINAL RIGGED MODEL NOT IMPORTED";
            }
            SetLayerRecursively(previewModel, PreviewLayer);
            FramePreviewModel();
            if (previewTexture != null && previewCamera != null) previewCamera.targetTexture = previewTexture;
            if (previewImage != null) previewImage.texture = previewTexture;
        }

        private void BuildPreviewStage()
        {
            previewStage = new GameObject("AETHER RIFT | ISOLATED HERO PREVIEW STAGE");
            previewStage.transform.position = new Vector3(0f, 1200f, 0f);
            previewStage.layer = PreviewLayer;
            previewTexture = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32);
            previewTexture.name = "Aether Hero Select Preview RT";
            previewTexture.Create();

            GameObject cameraObject = new GameObject("Hero Preview Camera");
            cameraObject.transform.SetParent(previewStage.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.8f, 7f);
            cameraObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.025f, 0.07f, 0.12f, 1f);
            previewCamera.fieldOfView = 32f;
            previewCamera.nearClipPlane = 0.05f;
            previewCamera.farClipPlane = 40f;
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.targetTexture = previewTexture;
            previewCamera.enabled = true;

            GameObject keyLightObject = new GameObject("Hero Preview Key Light");
            keyLightObject.transform.SetParent(previewStage.transform, false);
            keyLightObject.transform.localPosition = new Vector3(-3f, 5f, 4f);
            Light keyLight = keyLightObject.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 1.5f;
            keyLight.color = new Color(0.82f, 0.91f, 1f);
            keyLightObject.transform.rotation = Quaternion.Euler(35f, -25f, 0f);

            GameObject fillLightObject = new GameObject("Hero Preview Fill Light");
            fillLightObject.transform.SetParent(previewStage.transform, false);
            Light fillLight = fillLightObject.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.range = 9f;
            fillLight.intensity = 18f;
            fillLight.color = new Color(0.35f, 0.58f, 1f);
            fillLightObject.transform.localPosition = new Vector3(2f, 2f, -2f);
        }

        private void FramePreviewModel()
        {
            if (previewModel == null || previewCamera == null) return;
            Renderer[] renderers = previewModel.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 target = bounds.center;
            float size = Mathf.Max(bounds.size.y, bounds.size.x, bounds.size.z, 2.8f);
            previewCamera.transform.position = target + new Vector3(0f, size * 0.14f, size * 2.55f);
            previewCamera.transform.LookAt(target + Vector3.up * (size * 0.05f));
        }

        private void Update()
        {
            if (previewModel != null) previewModel.transform.Rotate(Vector3.up, 14f * Time.unscaledDeltaTime, Space.Self);
        }

        private void ConfirmSelection()
        {
            if (confirmed || selectedIndex < 0 || selectedIndex >= roster.Length || roster[selectedIndex] == null) return;
            confirmed = true;
            AetherHeroDefinition selected = roster[selectedIndex];
            Action<AetherHeroDefinition, AetherDifficulty> callback = onConfirmed;
            Destroy(gameObject);
            if (callback != null) callback(selected, difficulty);
        }

        private void ClearPreviewModel()
        {
            if (previewPivot != null) Destroy(previewPivot.gameObject);
            previewPivot = null;
            previewModel = null;
            if (previewBodyMaterial != null) Destroy(previewBodyMaterial);
            if (previewGlowMaterial != null) Destroy(previewGlowMaterial);
            previewBodyMaterial = null;
            previewGlowMaterial = null;
        }

        private void OnDestroy()
        {
            ClearPreviewModel();
            if (previewStage != null) Destroy(previewStage);
            if (previewTexture != null)
            {
                previewTexture.Release();
                Destroy(previewTexture);
            }
        }

        private static Material CreatePreviewMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader) { color = color, enableInstancing = true };
            return material;
        }

        private static Color RoleColor(AetherHeroRole role)
        {
            switch (role)
            {
                case AetherHeroRole.Guardian: return new Color(0.95f, 0.69f, 0.22f);
                case AetherHeroRole.Arcanist: return new Color(0.32f, 0.55f, 0.95f);
                case AetherHeroRole.Support: return new Color(0.3f, 0.85f, 0.57f);
                case AetherHeroRole.Controller: return new Color(0.35f, 0.85f, 0.93f);
                default: return new Color(0.68f, 0.35f, 0.91f);
            }
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            if (target == null) return;
            target.layer = layer;
            foreach (Transform child in target.transform) SetLayerRecursively(child.gameObject, layer);
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 position)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = pivot;
            rect.sizeDelta = size; rect.anchoredPosition = position;
            return rect;
        }

        private static void CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 position, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 position, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 position, string label, Color color, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(Mathf.Min(1f, color.r + 0.12f), Mathf.Min(1f, color.g + 0.12f), Mathf.Min(1f, color.b + 0.12f), 1f);
            colors.pressedColor = new Color(color.r * 0.75f, color.g * 0.75f, color.b * 0.75f, 1f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Text text = CreateText("LABEL", rect, label, 17, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-12f, -8f), Vector2.zero, Color.white);
            text.fontStyle = FontStyle.Bold;
            return button;
        }
    }
}
