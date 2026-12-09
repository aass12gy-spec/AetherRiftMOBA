using UnityEngine;
using UnityEngine.UI;

namespace AetherRift
{
    /// <summary>Compact mobile skill-upgrade panel. It appears only while the hero has unspent skill points.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherSkillUpgradeHUD : MonoBehaviour
    {
        private AetherHeroSkillProgression skills;
        private AetherAbilityController abilities;
        private Canvas canvas;
        private GameObject panel;
        private Text pointsLabel;
        private Button[] buttons = new Button[AetherGameConfig.ActiveAbilityCount];
        private Text[] labels = new Text[AetherGameConfig.ActiveAbilityCount];
        private float nextRefresh;

        private void Start()
        {
            skills = GetComponent<AetherHeroSkillProgression>();
            abilities = GetComponent<AetherAbilityController>();
            if (skills == null || abilities == null) return;
            skills.SkillStateChanged += Refresh;
            Build();
            Refresh();
        }

        private void Build()
        {
            GameObject canvasObject = new GameObject("AETHER RIFT | SKILL UPGRADE HUD");
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 145;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            RectTransform panelRect = CreateRect("SKILL POINTS PANEL", canvasObject.transform,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(710f, 122f), new Vector2(0f, 16f));
            Image panelImage = panelRect.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.025f, 0.055f, 0.09f, 0.93f);
            panel = panelRect.gameObject;
            pointsLabel = CreateText("POINTS LABEL", panelRect, "SKILL POINTS: 1", 16,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(430f, 25f), new Vector2(0f, -7f), new Color(0.95f, 0.78f, 0.34f));

            for (int i = 0; i < buttons.Length; i++)
            {
                int slot = i;
                float x = -255f + i * 170f;
                RectTransform buttonRect = CreateRect("UPGRADE SKILL " + i, panelRect,
                    new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(158f, 78f), new Vector2(x, 6f));
                Image image = buttonRect.gameObject.AddComponent<Image>();
                image.color = new Color(0.12f, 0.2f, 0.3f, 1f);
                Button button = buttonRect.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(delegate
                {
                    if (skills != null && skills.TryUpgrade(slot)) Refresh();
                });
                buttons[i] = button;
                labels[i] = CreateText("SKILL LABEL", buttonRect, "SKILL", 14,
                    Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                    new Vector2(-8f, -6f), Vector2.zero, Color.white);
            }
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextRefresh)
            {
                Refresh();
                nextRefresh = Time.unscaledTime + 0.2f;
            }
        }

        private void Refresh()
        {
            if (skills == null || abilities == null || panel == null) return;
            int points = skills.SkillPoints;
            panel.SetActive(points > 0);
            if (pointsLabel != null) pointsLabel.text = "SKILL POINTS AVAILABLE: " + points;
            for (int i = 0; i < buttons.Length; i++)
            {
                AetherAbilityDefinition ability = abilities.GetAbility(i);
                int rank = skills.GetRank(i);
                bool canUpgrade = skills.CanUpgrade(i);
                if (labels[i] != null)
                {
                    string name = ability != null ? ability.displayName : "Unavailable";
                    labels[i].text = "+  " + name + "\nRANK " + rank + (i == 3 ? " / 3" : " / 5");
                }
                if (buttons[i] != null) buttons[i].interactable = canUpgrade;
            }
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 position)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax; rect.pivot = pivot;
            rect.sizeDelta = size; rect.anchoredPosition = position;
            return rect;
        }

        private static Text CreateText(string name, Transform parent, string value, int fontSize,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 position, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private void OnDestroy()
        {
            if (skills != null) skills.SkillStateChanged -= Refresh;
        }
    }
}
