using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace AetherRift
{
    /// <summary>Compact objective bar attached to the match Canvas and driven by the neutral boss cycle.</summary>
    [DisallowMultipleComponent]
    public sealed class AetherObjectiveHUD : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.025f, 0.04f, 0.075f, 0.91f);
        private static readonly Color FillColor = new Color(0.62f, 0.25f, 0.92f, 1f);
        private Canvas canvas;
        private AetherNeutralBossController boss;
        private Image healthFill;
        private Text titleText;
        private Text statusText;
        private float nextRefresh;
        private float noticeUntil;
        private string objectiveNotice;

        private IEnumerator Start()
        {
            // The HUD Canvas is created by AetherCanvasHUD.Start; wait for that runtime setup.
            int attempts = 0;
            while (canvas == null && attempts++ < 120)
            {
                Canvas[] canvases = GetComponentsInChildren<Canvas>(true);
                if (canvases.Length > 0) canvas = canvases[0];
                if (canvas == null) yield return null;
            }
            if (canvas == null)
            {
                Debug.LogWarning("Aether Rift: Objective HUD could not find the match Canvas.", this);
                yield break;
            }

            boss = AetherNeutralBossController.Active;
            RectTransform safeRoot = canvas.transform.Find("SAFE AREA ROOT") as RectTransform;
            BuildWidget(safeRoot != null ? safeRoot : canvas.transform as RectTransform);
            if (boss != null && boss.Vitals != null) boss.Vitals.HealthChanged += HandleBossHealthChanged;
            AetherNeutralBossController.BossDefeated += HandleBossDefeated;
            AetherNeutralBossController.BossRespawned += HandleBossRespawned;
            RefreshStatus();
        }

        private void BuildWidget(RectTransform parent)
        {
            GameObject panel = new GameObject("RIFT OBJECTIVE | PANEL", typeof(RectTransform), typeof(Image));
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.SetParent(parent, false);
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -18f);
            panelRect.sizeDelta = new Vector2(470f, 72f);
            panel.GetComponent<Image>().color = PanelColor;

            titleText = CreateText("OBJECTIVE TITLE", panelRect, "VERDANT RIFT GUARDIAN", 19,
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, 30f), new Vector2(8f, -2f),
                new Color(0.94f, 0.84f, 1f, 1f));

            GameObject barBack = new GameObject("OBJECTIVE HEALTH BACK", typeof(RectTransform), typeof(Image));
            RectTransform barRect = barBack.GetComponent<RectTransform>();
            barRect.SetParent(panelRect, false);
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 25f);
            barRect.sizeDelta = new Vector2(-28f, 11f);
            barBack.GetComponent<Image>().color = new Color(0.09f, 0.1f, 0.15f, 1f);

            GameObject fill = new GameObject("OBJECTIVE HEALTH FILL", typeof(RectTransform), typeof(Image));
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.SetParent(barRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            healthFill = fill.GetComponent<Image>();
            healthFill.color = FillColor;
            healthFill.type = Image.Type.Filled;
            healthFill.fillMethod = Image.FillMethod.Horizontal;
            healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            healthFill.fillAmount = 1f;

            statusText = CreateText("OBJECTIVE STATUS", panelRect, "PHASE I  •  100%", 14,
                TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(0.5f, 0f), new Vector2(0f, 23f), new Vector2(8f, 0f), Color.white);
        }

        private static Text CreateText(string name, RectTransform parent, string value, int size,
            TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 sizeDelta, Vector2 position, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = sizeDelta;
            rect.anchoredPosition = position;
            Text text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.25f;
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (boss == null) boss = AetherNeutralBossController.Active;
            if (boss == null || boss.Vitals == null || titleText == null || statusText == null) return;
            if (Time.unscaledTime < noticeUntil && !string.IsNullOrEmpty(objectiveNotice))
                titleText.text = objectiveNotice;
            else
                titleText.text = "VERDANT RIFT GUARDIAN";

            if (boss.IsWaitingForRespawn)
            {
                if (healthFill != null) healthFill.fillAmount = 0f;
                statusText.text = "REAWAKENS IN  " + FormatTime(boss.SecondsUntilRespawn);
                return;
            }

            float health = boss.Vitals.Health01;
            if (healthFill != null) healthFill.fillAmount = health;
            statusText.text = "PHASE " + ToRoman(boss.Phase) + "  •  " + Mathf.CeilToInt(health * 100f) + "% HEALTH" +
                (boss.IsTelegraphing ? "  •  WARNING" : string.Empty);
        }

        private void HandleBossHealthChanged(AetherUnitVitals changed, float previous, float current)
        {
            RefreshStatus();
        }

        private void HandleBossDefeated(AetherTeam creditedTeam)
        {
            objectiveNotice = creditedTeam == AetherTeam.Azure ? "AZURE TEAM CLAIMED THE RIFT" :
                creditedTeam == AetherTeam.Crimson ? "CRIMSON TEAM CLAIMED THE RIFT" : "RIFT GUARDIAN DEFEATED";
            noticeUntil = Time.unscaledTime + 4f;
            RefreshStatus();
        }

        private void HandleBossRespawned()
        {
            objectiveNotice = "THE GUARDIAN HAS RETURNED";
            noticeUntil = Time.unscaledTime + 3f;
            RefreshStatus();
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        private static string ToRoman(int value)
        {
            return value == 1 ? "I" : value == 2 ? "II" : "III";
        }

        private void OnDestroy()
        {
            if (boss != null && boss.Vitals != null) boss.Vitals.HealthChanged -= HandleBossHealthChanged;
            AetherNeutralBossController.BossDefeated -= HandleBossDefeated;
            AetherNeutralBossController.BossRespawned -= HandleBossRespawned;
        }
    }
}
