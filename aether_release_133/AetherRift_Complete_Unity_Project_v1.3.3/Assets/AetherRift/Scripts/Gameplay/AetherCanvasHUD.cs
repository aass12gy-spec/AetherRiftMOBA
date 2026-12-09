using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace AetherRift
{
    /// <summary>
    /// Runtime uGUI HUD for the offline MOBA. The canvas is generated from code so the source pack
    /// does not depend on external UI prefabs. IMGUI HUD remains in the project as a legacy fallback.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AetherCanvasHUD : MonoBehaviour
    {
        private static readonly Color PanelColor = new Color(0.025f, 0.045f, 0.075f, 0.88f);
        private static readonly Color PanelLight = new Color(0.08f, 0.12f, 0.18f, 0.94f);
        private static readonly Color AccentBlue = new Color(0.12f, 0.62f, 0.94f, 1f);
        private static readonly Color AccentRed = new Color(0.88f, 0.2f, 0.22f, 1f);
        private static readonly Color AccentGold = new Color(0.95f, 0.68f, 0.19f, 1f);
        private static readonly Color AccentGreen = new Color(0.18f, 0.78f, 0.47f, 1f);

        [SerializeField] private AetherPlayerController player;
        private AetherUnitVitals vitals;
        private AetherAbilityController abilities;
        private AetherHeroProgression progression;
        private AetherEconomy economy;
        private AetherTalentSystem talents;
        private AetherQualityManager quality;
        private AetherHeroRespawnController respawnController;

        private Canvas canvas;
        private Text titleText;
        private Text scoreboardText;
        private Text goldText;
        private Text levelText;
        private Text healthText;
        private Text energyText;
        private Image healthFill;
        private Image energyFill;
        private Image xpFill;
        private Text[] abilityLabels = new Text[4];
        private Button[] abilityButtons = new Button[4];
        private Text attackLabel;
        private RectTransform minimapContent;
        private readonly List<Image> minimapDots = new List<Image>();
        private AetherUnitVitals[] mapUnits = new AetherUnitVitals[0];
        private float nextMapUpdate;
        private float nextHudUpdate;
        private GameObject shopPanel;
        private GameObject talentPanel;
        private GameObject pausePanel;
        private GameObject resultPanel;
        private GameObject deathOverlay;
        private Text respawnStatusText;
        private Text shopGoldLabel;
        private Text talentDescription;
        private Text qualityLabel;
        private Button[] shopButtons = new Button[6];
        private Button[] sellButtons = new Button[AetherEconomy.InventoryCapacity];
        private Button[] talentButtons = new Button[3];
        private readonly List<Text> shopButtonLabels = new List<Text>();
        private readonly List<Text> sellButtonLabels = new List<Text>();
        private bool built;

        public void Bind(AetherPlayerController controller) { player = controller; }

        private void Start()
        {
            CacheSystems();
            EnsureEventSystem();
            BuildCanvas();
            built = true;
            RefreshAll();
        }

        private void CacheSystems()
        {
            if (player == null) player = GetComponent<AetherPlayerController>();
            vitals = GetComponent<AetherUnitVitals>();
            abilities = GetComponent<AetherAbilityController>();
            progression = GetComponent<AetherHeroProgression>();
            economy = GetComponent<AetherEconomy>();
            talents = GetComponent<AetherTalentSystem>();
            respawnController = GetComponent<AetherHeroRespawnController>();
            quality = FindAnyObjectByType<AetherQualityManager>();
        }

        private static void EnsureEventSystem()
        {
            EventSystem current = EventSystem.current;
            if (current != null) return;
            GameObject eventRoot = new GameObject("AETHER RIFT | UI EVENT SYSTEM");
            eventRoot.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule inputModule = eventRoot.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
#elif ENABLE_LEGACY_INPUT_MANAGER
            eventRoot.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildCanvas()
        {
            GameObject canvasRoot = new GameObject("AETHER RIFT | CANVAS HUD");
            canvas = canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRoot.AddComponent<GraphicRaycaster>();
            RectTransform canvasRect = canvasRoot.GetComponent<RectTransform>();
            RectTransform root = CreateRect("SAFE AREA ROOT", canvasRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<AetherSafeAreaFitter>();

            BuildTopStatus(root);
            BuildScoreboard(root);
            BuildQuickButtons(root);
            BuildMinimap(root);
            BuildJoystick(root);
            BuildCombatButtons(root);
            BuildShopPanel(root);
            BuildTalentPanel(root);
            BuildPausePanel(root);
            BuildDeathOverlay(root);
            BuildResultPanel(root);
        }

        private void BuildTopStatus(RectTransform root)
        {
            RectTransform status = CreatePanel("PLAYER STATUS", root, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(470f, 138f), new Vector2(20f, -18f), PanelColor);
            titleText = CreateText("GAME TITLE", status, "AETHER RIFT  |  OFFLINE 5v5", 22, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(245f, 36f), new Vector2(15f, -7f), AccentGold);
            healthFill = CreateBar("HEALTH BAR", status, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(430f, 22f), new Vector2(18f, -52f), new Color(0.16f, 0.2f, 0.23f), new Color(0.13f, 0.78f, 0.38f));
            healthText = CreateText("HEALTH TEXT", status, "HP", 15, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(430f, 22f), new Vector2(18f, -52f), Color.white);
            energyFill = CreateBar("ENERGY BAR", status, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(430f, 17f), new Vector2(18f, -80f), new Color(0.16f, 0.2f, 0.23f), new Color(0.12f, 0.55f, 0.96f));
            energyText = CreateText("ENERGY TEXT", status, "ENERGY", 13, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(430f, 17f), new Vector2(18f, -80f), Color.white);
            xpFill = CreateBar("EXPERIENCE BAR", status, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(430f, 10f), new Vector2(18f, -105f), new Color(0.16f, 0.2f, 0.23f), AccentGold);
            levelText = CreateText("LEVEL TEXT", status, "LEVEL 1", 14, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(430f, 20f), new Vector2(18f, -119f), Color.white);
            goldText = CreateText("GOLD TEXT", status, "GOLD  500", 18, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(240f, 32f), new Vector2(-12f, -12f), AccentGold);
        }

        private void BuildScoreboard(RectTransform root)
        {
            RectTransform panel = CreatePanel("MATCH SCOREBOARD", root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(590f, 58f), new Vector2(0f, -18f), PanelColor);
            scoreboardText = CreateText("SCORE CLOCK", panel, "AZURE  0  -  0  CRIMSON     00:00", 22,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
        }

        private void BuildQuickButtons(RectTransform root)
        {
            CreateButton("SHOP", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(140f, 58f), new Vector2(-535f, -20f), "SHOP", AccentGold, ToggleShop);
            CreateButton("TALENTS", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(140f, 58f), new Vector2(-380f, -20f), "TALENTS", AccentBlue, ToggleTalents);
            CreateButton("PAUSE", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(140f, 58f), new Vector2(-225f, -20f), "PAUSE", new Color(0.35f, 0.42f, 0.52f), TogglePause);
        }

        private void BuildMinimap(RectTransform root)
        {
            RectTransform panel = CreatePanel("TACTICAL MINIMAP", root, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(250f, 170f), new Vector2(-20f, -92f), new Color(0.025f, 0.06f, 0.075f, 0.92f));
            CreateText("MAP LABEL", panel, "TACTICAL MAP", 15, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(230f, 24f), new Vector2(8f, -5f), AccentGold);
            minimapContent = CreateRect("MAP CONTENT", panel, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(-16f, -36f), new Vector2(8f, -30f));
            Image background = minimapContent.gameObject.AddComponent<Image>();
            background.color = new Color(0.12f, 0.23f, 0.21f, 0.75f);
            CreateMinimapLane(minimapContent, new Vector2(0.5f, 0.17f), new Vector2(220f, 7f));
            CreateMinimapLane(minimapContent, new Vector2(0.5f, 0.5f), new Vector2(220f, 7f));
            CreateMinimapLane(minimapContent, new Vector2(0.5f, 0.83f), new Vector2(220f, 7f));
        }

        private void CreateMinimapLane(RectTransform parent, Vector2 anchor, Vector2 size)
        {
            RectTransform lane = CreateRect("LANE", parent, anchor, anchor, new Vector2(0.5f, 0.5f),
                size, Vector2.zero);
            Image image = lane.gameObject.AddComponent<Image>();
            image.color = new Color(0.67f, 0.7f, 0.68f, 0.35f);
        }

        private void BuildJoystick(RectTransform root)
        {
            RectTransform joystick = CreateRect("VIRTUAL JOYSTICK", root, Vector2.zero, Vector2.zero,
                new Vector2(0f, 0f), new Vector2(230f, 230f), new Vector2(145f, 145f));
            Image outer = joystick.gameObject.AddComponent<Image>();
            outer.color = new Color(0.1f, 0.18f, 0.28f, 0.72f);
            outer.raycastTarget = true;
            RectTransform handle = CreateRect("JOYSTICK HANDLE", joystick, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(92f, 92f), Vector2.zero);
            Image knob = handle.gameObject.AddComponent<Image>();
            knob.color = new Color(0.25f, 0.7f, 0.95f, 0.92f);
            knob.raycastTarget = false;
            joystick.gameObject.AddComponent<AetherVirtualJoystick>().Initialize(player, handle);
            CreateText("MOVE LABEL", joystick, "MOVE", 17, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, -76f), Color.white);
        }

        private void BuildCombatButtons(RectTransform root)
        {
            Vector2[] positions =
            {
                new Vector2(-430f, 130f), new Vector2(-320f, 248f), new Vector2(-205f, 355f), new Vector2(-85f, 245f)
            };
            Color[] colors = { new Color(0.18f, 0.5f, 0.8f), new Color(0.34f, 0.38f, 0.82f), new Color(0.18f, 0.65f, 0.66f), new Color(0.7f, 0.38f, 0.9f) };
            for (int i = 0; i < 4; i++)
            {
                int slot = i;
                Button button = CreateButton("ABILITY " + i, root, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(1f, 0f), new Vector2(i == 3 ? 132f : 112f, i == 3 ? 132f : 112f),
                    positions[i], "SKILL " + (i + 1), colors[i], delegate { if (player != null) player.CastAbility(slot); });
                abilityButtons[i] = button;
                abilityLabels[i] = button.GetComponentInChildren<Text>();
            }
            Button attack = CreateButton("BASIC ATTACK", root, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(190f, 82f), new Vector2(-195f, 82f),
                "BASIC ATTACK", AccentRed, delegate { if (player != null) player.BasicAttackNearest(); });
            attackLabel = attack.GetComponentInChildren<Text>();
        }

        private void BuildShopPanel(RectTransform root)
        {
            shopPanel = CreatePanel("SHOP WINDOW", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(980f, 690f), Vector2.zero, PanelColor).gameObject;
            CreateText("SHOP TITLE", shopPanel.transform as RectTransform, "AETHER ARMORY  |  BUY EQUIPMENT", 28,
                TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(700f, 54f), new Vector2(24f, -16f), AccentGold);
            shopGoldLabel = CreateText("SHOP GOLD", shopPanel.transform as RectTransform, "GOLD 500", 22,
                TextAnchor.MiddleRight, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(240f, 48f), new Vector2(-25f, -18f), AccentGold);

            IReadOnlyList<AetherItemDefinition> items = AetherItemCatalog.All;
            for (int i = 0; i < shopButtons.Length; i++)
            {
                int index = i;
                AetherItemDefinition item = index < items.Count ? items[index] : null;
                Vector2 pos = new Vector2(-235f + (i % 2) * 470f, 205f - (i / 2) * 125f);
                shopButtons[i] = CreateButton("BUY " + i, shopPanel.transform as RectTransform,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(440f, 104f), pos,
                    item != null ? item.displayName + "\n" + item.cost + " GOLD\n" + item.description : "ITEM",
                    new Color(0.11f, 0.22f, 0.32f), delegate { if (economy != null && item != null) economy.TryPurchase(item); });
                shopButtonLabels.Add(shopButtons[i].GetComponentInChildren<Text>());
            }
            CreateText("INVENTORY TITLE", shopPanel.transform as RectTransform, "INVENTORY  |  TAP TO SELL (60% REFUND)", 18,
                TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(650f, 35f), new Vector2(24f, 82f), Color.white);
            for (int i = 0; i < sellButtons.Length; i++)
            {
                int index = i;
                sellButtons[i] = CreateButton("SELL SLOT " + i, shopPanel.transform as RectTransform,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(145f, 56f), new Vector2(100f + i * 155f, 28f), "EMPTY",
                    new Color(0.27f, 0.17f, 0.18f), delegate { SellInventorySlot(index); });
                sellButtonLabels.Add(sellButtons[i].GetComponentInChildren<Text>());
            }
            CreateButton("CLOSE SHOP", shopPanel.transform as RectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(145f, 56f), new Vector2(-95f, 28f), "CLOSE", AccentRed,
                delegate { CloseShop(); });
            shopPanel.SetActive(false);
        }

        private void BuildTalentPanel(RectTransform root)
        {
            talentPanel = CreatePanel("TALENT WINDOW", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(940f, 510f), Vector2.zero, PanelColor).gameObject;
            CreateText("TALENT TITLE", talentPanel.transform as RectTransform, "CHOOSE YOUR PATH", 30,
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 65f), new Vector2(0f, -15f), AccentGold);
            AetherTalentChoice[] choices = AetherTalentSystem.GetChoices();
            Color[] colors = { new Color(0.65f, 0.24f, 0.23f), new Color(0.31f, 0.28f, 0.72f), new Color(0.18f, 0.55f, 0.38f) };
            for (int i = 0; i < talentButtons.Length; i++)
            {
                int index = i;
                AetherTalentChoice choice = choices[index];
                talentButtons[i] = CreateButton("TALENT " + choice.path, talentPanel.transform as RectTransform,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(270f, 235f), new Vector2(-305f + i * 305f, 22f),
                    choice.title + "\n" + choice.path + "\n" + choice.description,
                    colors[i], delegate { SelectTalent(choices[index]); });
            }
            talentDescription = CreateText("TALENT STATUS", talentPanel.transform as RectTransform, "Choose one talent for this match.", 18,
                TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 45f), new Vector2(0f, 15f), Color.white);
            CreateButton("CLOSE TALENTS", talentPanel.transform as RectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(130f, 52f), new Vector2(-80f, -18f), "CLOSE", AccentRed,
                delegate { CloseTalents(); });
            talentPanel.SetActive(false);
        }

        private void BuildPausePanel(RectTransform root)
        {
            pausePanel = CreatePanel("PAUSE WINDOW", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(620f, 400f), Vector2.zero, PanelColor).gameObject;
            CreateText("PAUSE TITLE", pausePanel.transform as RectTransform, "MATCH PAUSED", 32,
                TextAnchor.MiddleCenter, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, 68f), new Vector2(0f, -15f), AccentGold);
            CreateButton("RESUME", pausePanel.transform as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(420f, 70f), new Vector2(0f, 55f), "RESUME MATCH", AccentGreen,
                delegate { SetPause(false); });
            qualityLabel = CreateText("QUALITY LABEL", pausePanel.transform as RectTransform, "GRAPHICS: HIGH", 19,
                TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(420f, 35f), new Vector2(0f, -20f), Color.white);
            CreateButton("QUALITY", pausePanel.transform as RectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(420f, 64f), new Vector2(0f, -85f), "CHANGE GRAPHICS", AccentBlue,
                CycleQuality);
            CreateButton("CLOSE PAUSE", pausePanel.transform as RectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(1f, 1f), new Vector2(110f, 48f), new Vector2(-18f, -15f), "CLOSE", AccentRed,
                delegate { SetPause(false); });
            pausePanel.SetActive(false);
        }

        private void BuildDeathOverlay(RectTransform root)
        {
            deathOverlay = CreatePanel("RESPAWN OVERLAY", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(520f, 180f), Vector2.zero, new Color(0.025f, 0.035f, 0.055f, 0.94f)).gameObject;
            respawnStatusText = CreateText("RESPAWN STATUS", deathOverlay.transform,
                "DEFEATED\nRETURNING TO BASE", 28, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
            deathOverlay.SetActive(false);
        }

        private void BuildResultPanel(RectTransform root)
        {
            resultPanel = CreatePanel("MATCH RESULT", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(700f, 300f), Vector2.zero, PanelColor).gameObject;
            CreateText("RESULT LABEL", resultPanel.transform as RectTransform, "MATCH COMPLETE", 36,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, AccentGold);
            resultPanel.SetActive(false);
        }

        private void Update()
        {
            if (!built) return;
            bool defeated = vitals != null && !vitals.IsAlive && respawnController != null && respawnController.IsWaitingToRespawn;
            if (deathOverlay != null && deathOverlay.activeSelf != defeated) deathOverlay.SetActive(defeated);
            if (defeated && respawnStatusText != null)
            {
                int seconds = Mathf.CeilToInt(respawnController.RemainingRespawnSeconds);
                respawnStatusText.text = "DEFEATED\nRETURNING TO BASE IN " + seconds + "s";
            }
            if (Time.unscaledTime >= nextHudUpdate)
            {
                RefreshAll();
                nextHudUpdate = Time.unscaledTime + 0.12f;
            }
            if (Time.unscaledTime >= nextMapUpdate)
            {
                RefreshMinimap();
                nextMapUpdate = Time.unscaledTime + 0.45f;
            }
            AetherMatchManager match = AetherMatchManager.Instance;
            if (match != null && match.IsMatchOver && !resultPanel.activeSelf)
            {
                Text result = resultPanel.GetComponentInChildren<Text>();
                if (result != null) result.text = match.WinningTeam == AetherTeam.Azure ? "VICTORY  |  THE RIFT IS YOURS" : "DEFEAT  |  THE RIFT HAS FALLEN";
                resultPanel.SetActive(true);
            }
        }

        private void RefreshAll()
        {
            if (vitals == null) CacheSystems();
            if (vitals == null) return;
            if (healthFill != null) healthFill.fillAmount = vitals.Health01;
            if (healthText != null) healthText.text = "HP  " + Mathf.CeilToInt(vitals.CurrentHealth) + " / " + Mathf.CeilToInt(vitals.MaxHealth);
            if (abilities != null)
            {
                float energyRatio = abilities.EnergyCapacity <= 0f ? 0f : abilities.CurrentEnergy / abilities.EnergyCapacity;
                if (energyFill != null) energyFill.fillAmount = energyRatio;
                if (energyText != null) energyText.text = "ENERGY  " + Mathf.CeilToInt(abilities.CurrentEnergy) + " / " + Mathf.CeilToInt(abilities.EnergyCapacity);
                for (int i = 0; i < abilityLabels.Length; i++)
                {
                    AetherAbilityDefinition ability = abilities.GetAbility(i);
                    float cooldown = abilities.GetCooldownRemaining(i);
                    string name = ability != null && !string.IsNullOrWhiteSpace(ability.displayName) ? ability.displayName : "SKILL " + (i + 1);
                    int rank = abilities.GetSkillRank(i);
                    if (abilityLabels[i] != null)
                    {
                        string status = rank <= 0 ? "LOCKED  |  UPGRADE" : "R" + rank;
                        if (cooldown > 0.05f) status = cooldown.ToString("0") + "s";
                        abilityLabels[i].text = name + "\n" + status;
                    }
                    if (abilityButtons[i] != null)
                        abilityButtons[i].interactable = rank > 0 && cooldown <= 0.05f && vitals.IsAlive;
                }
            }
            if (progression != null)
            {
                levelText.text = "LEVEL " + progression.Level + "   XP " + progression.Experience + " / " +
                    (progression.Level >= AetherGameConfig.MaxHeroLevel ? "MAX" : progression.ExperienceToNext.ToString());
                int threshold = progression.ExperienceToNext;
                xpFill.fillAmount = threshold <= 0 ? 1f : Mathf.Clamp01((float)progression.Experience / threshold);
            }
            if (economy != null)
            {
                goldText.text = "GOLD  " + economy.Gold;
                if (shopGoldLabel != null) shopGoldLabel.text = "GOLD  " + economy.Gold;
                RefreshShopButtons();
            }
            if (talents != null && talentDescription != null && talents.Selected != null)
                talentDescription.text = "SELECTED: " + talents.Selected.title + "  |  " + talents.Selected.description;
            AetherMatchManager manager = AetherMatchManager.Instance;
            if (manager != null && scoreboardText != null)
            {
                int seconds = Mathf.FloorToInt(manager.ElapsedSeconds);
                scoreboardText.text = "AZURE  " + manager.AzureKills + "  -  " + manager.CrimsonKills +
                    "  CRIMSON     " + (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            }
            if (qualityLabel != null && quality != null) qualityLabel.text = "CURRENT GRAPHICS: " + quality.CurrentPreset.ToString().ToUpperInvariant();
        }

        private void RefreshShopButtons()
        {
            IReadOnlyList<AetherItemDefinition> items = AetherItemCatalog.All;
            for (int i = 0; i < shopButtons.Length; i++)
            {
                AetherItemDefinition item = i < items.Count ? items[i] : null;
                if (shopButtons[i] != null) shopButtons[i].interactable = economy != null && item != null && economy.CanPurchase(item);
            }
            if (economy == null) return;
            for (int i = 0; i < sellButtons.Length; i++)
            {
                bool hasItem = i < economy.Inventory.Count && economy.Inventory[i] != null;
                sellButtons[i].interactable = hasItem;
                sellButtonLabels[i].text = hasItem ? "SELL\n" + economy.Inventory[i].displayName : "EMPTY";
            }
        }

        private void RefreshMinimap()
        {
            mapUnits = FindObjectsByType<AetherUnitVitals>(FindObjectsSortMode.None);
            int needed = Mathf.Min(mapUnits.Length, 80);
            while (minimapDots.Count < needed)
            {
                GameObject dot = new GameObject("MAP UNIT DOT", typeof(RectTransform), typeof(Image));
                dot.transform.SetParent(minimapContent, false);
                RectTransform dotRect = dot.GetComponent<RectTransform>();
                dotRect.sizeDelta = new Vector2(9f, 9f);
                minimapDots.Add(dot.GetComponent<Image>());
            }
            for (int i = 0; i < minimapDots.Count; i++)
            {
                bool visible = i < needed && mapUnits[i] != null && mapUnits[i].IsAlive;
                minimapDots[i].gameObject.SetActive(visible);
                if (!visible) continue;
                AetherUnitVitals unit = mapUnits[i];
                Color color = unit.Team == AetherTeam.Azure ? AccentBlue : unit.Team == AetherTeam.Crimson ? AccentRed : AccentGold;
                minimapDots[i].color = color;
                RectTransform rect = minimapDots[i].rectTransform;
                float nx = Mathf.InverseLerp(-56f, 56f, unit.transform.position.x);
                float ny = Mathf.InverseLerp(-40f, 40f, unit.transform.position.z);
                rect.anchorMin = rect.anchorMax = new Vector2(nx, ny);
                rect.anchoredPosition = Vector2.zero;
            }
        }

        private void ToggleShop()
        {
            bool open = !shopPanel.activeSelf;
            shopPanel.SetActive(open); talentPanel.SetActive(false); pausePanel.SetActive(false);
            SetPause(open);
        }

        private void ToggleTalents()
        {
            bool open = !talentPanel.activeSelf;
            talentPanel.SetActive(open); shopPanel.SetActive(false); pausePanel.SetActive(false);
            SetPause(open);
        }

        private void TogglePause()
        {
            bool open = !pausePanel.activeSelf;
            pausePanel.SetActive(open); shopPanel.SetActive(false); talentPanel.SetActive(false);
            SetPause(open);
        }

        private void CloseShop()
        {
            if (shopPanel != null) shopPanel.SetActive(false);
            SetPause(false);
        }

        private void CloseTalents()
        {
            if (talentPanel != null) talentPanel.SetActive(false);
            SetPause(false);
        }

        private void SetPause(bool paused)
        {
            AetherMatchManager match = AetherMatchManager.Instance;
            if (match != null && !match.IsMatchOver) match.SetPaused(paused);
        }

        private void CycleQuality()
        {
            if (quality == null) return;
            AetherGraphicsPreset next = (AetherGraphicsPreset)(((int)quality.CurrentPreset + 1) % 3);
            quality.Apply(next);
        }

        private void SelectTalent(AetherTalentChoice choice)
        {
            if (talents == null || choice == null) return;
            if (talents.TrySelect(choice))
            {
                talentDescription.text = "SELECTED: " + choice.title + "  |  " + choice.description;
                for (int i = 0; i < talentButtons.Length; i++) talentButtons[i].interactable = false;
            }
        }

        private void SellInventorySlot(int slot)
        {
            if (economy == null || slot < 0 || slot >= economy.Inventory.Count) return;
            AetherItemDefinition item = economy.Inventory[slot];
            if (item != null) economy.TrySell(item.id);
        }

        private static RectTransform CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 position, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return rect;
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

        private static Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 position, Color color)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value; text.fontSize = fontSize; text.alignment = alignment;
            text.color = color; text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow; text.raycastTarget = false;
            return text;
        }

        private static Image CreateBar(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 position, Color background, Color fill)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Image bg = rect.gameObject.AddComponent<Image>(); bg.color = background;
            GameObject child = new GameObject(name + " FILL", typeof(RectTransform));
            child.transform.SetParent(rect, false);
            RectTransform childRect = child.GetComponent<RectTransform>();
            childRect.anchorMin = Vector2.zero; childRect.anchorMax = Vector2.one;
            childRect.offsetMin = new Vector2(2f, 2f); childRect.offsetMax = new Vector2(-2f, -2f);
            Image image = child.AddComponent<Image>(); image.color = fill;
            image.type = Image.Type.Filled; image.fillMethod = Image.FillMethod.Horizontal; image.fillAmount = 1f;
            return image;
        }

        private static Button CreateButton(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 size, Vector2 position, string label, Color color, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, pivot, size, position);
            Image image = rect.gameObject.AddComponent<Image>(); image.color = color;
            Button button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.72f, 0.82f, 0.94f, 1f);
            colors.disabledColor = new Color(0.36f, 0.4f, 0.45f, 0.72f);
            button.colors = colors;
            button.onClick.AddListener(action);
            Text text = CreateText("LABEL", rect, label, 18, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(-12f, -8f), Vector2.zero, Color.white);
            text.fontStyle = FontStyle.Bold;
            return button;
        }
    }
}
