using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AetherRift
{
    /// <summary>
    /// Landscape mobile HUD: movement, combat, live status, minimap, item shop and talent selection.
    /// IMGUI is deliberately self-contained so the runtime scene needs no external UI package.
    /// </summary>
    public sealed class AetherMobileHUD : MonoBehaviour
    {
        [SerializeField] private AetherPlayerController player;
        private AetherUnitVitals vitals;
        private AetherAbilityController abilities;
        private AetherHeroProgression progression;
        private AetherEconomy economy;
        private AetherTalentSystem talentSystem;
        private AetherQualityManager qualityManager;
        private AetherUnitVitals[] minimapUnits = new AetherUnitVitals[0];
        private float nextMinimapRefresh;

        private int joystickFinger = -1;
        private Vector2 joystickOrigin;
        private Vector2 joystickValue;
        private Rect joystickRect;
        private Rect[] abilityRects;
        private Rect attackRect;
        private Rect healthRect;
        private Rect energyRect;
        private Rect shopToggleRect;
        private Rect talentToggleRect;
        private Rect pauseToggleRect;
        private Rect pausePanelRect;
        private Rect resumeRect;
        private Rect qualityRect;
        private Rect minimapRect;
        private Rect shopPanelRect;
        private Rect talentPanelRect;
        private Rect[] shopItemRects;
        private Rect[] sellItemRects;
        private Rect[] talentChoiceRects;
        private bool shopOpen;
        private bool talentOpen;
        private bool pauseMenuOpen;

        private GUIStyle titleStyle;
        private GUIStyle buttonStyle;
        private GUIStyle smallStyle;
        private GUIStyle barLabelStyle;
        private float uiScale = 1f;
        private float lastStyleScale = -1f;

        public void Bind(AetherPlayerController controller)
        {
            player = controller;
            CachePlayerSystems();
        }

        private void Awake() { CachePlayerSystems(); }

        private void CachePlayerSystems()
        {
            if (player == null) player = GetComponent<AetherPlayerController>();
            if (player == null) return;
            vitals = GetComponent<AetherUnitVitals>();
            abilities = GetComponent<AetherAbilityController>();
            progression = GetComponent<AetherHeroProgression>();
            economy = GetComponent<AetherEconomy>();
            talentSystem = GetComponent<AetherTalentSystem>();
            qualityManager = FindAnyObjectByType<AetherQualityManager>();
        }

        private void Update()
        {
            if (player == null) CachePlayerSystems();
            if (player == null) return;

            RefreshRects();
            if (Time.unscaledTime >= nextMinimapRefresh)
            {
                minimapUnits = FindObjectsByType<AetherUnitVitals>(FindObjectsSortMode.None);
                nextMinimapRefresh = Time.unscaledTime + 0.35f;
            }

#if ENABLE_INPUT_SYSTEM
            Touchscreen activeTouchscreen = Touchscreen.current;
            if (activeTouchscreen != null)
            {
                var touches = activeTouchscreen.touches;
                for (int i = 0; i < touches.Count; i++)
                {
                    var touch = touches[i];
                    bool began = touch.press.wasPressedThisFrame;
                    bool ended = touch.press.wasReleasedThisFrame;
                    bool active = touch.press.isPressed;
                    if (!began && !ended && !active) continue;
                    Vector2 screenPoint = touch.position.ReadValue();
                    Vector2 guiPoint = new Vector2(screenPoint.x, Screen.height - screenPoint.y);
                    ProcessTouch(touch.touchId.ReadValue(), guiPoint, began, ended, active);
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = new Vector2(touch.position.x, Screen.height - touch.position.y);
                bool began = touch.phase == TouchPhase.Began;
                bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                bool active = !ended;
                ProcessTouch(touch.fingerId, point, began, ended, active);
            }
#endif
        }

        private void ProcessTouch(int fingerId, Vector2 point, bool began, bool ended, bool active)
        {
            if (began)
            {
                if (HandleOverlayTap(point)) return;
                if (joystickRect.Contains(point) && joystickFinger < 0)
                {
                    joystickFinger = fingerId;
                    joystickOrigin = point;
                    joystickValue = Vector2.zero;
                }
                else
                {
                    bool consumed = false;
                    for (int slot = 0; slot < abilityRects.Length; slot++)
                    {
                        if (!abilityRects[slot].Contains(point)) continue;
                        player.CastAbility(slot);
                        consumed = true;
                        break;
                    }
                    if (!consumed && attackRect.Contains(point)) player.BasicAttackNearest();
                }
            }

            if (fingerId == joystickFinger)
            {
                if (ended || !active)
                {
                    joystickFinger = -1;
                    joystickValue = Vector2.zero;
                    joystickOrigin = joystickRect.center;
                    player.SetMoveInput(Vector2.zero);
                }
                else
                {
                    float radius = 76f * uiScale;
                    Vector2 delta = new Vector2(point.x - joystickOrigin.x, joystickOrigin.y - point.y) / radius;
                    joystickValue = Vector2.ClampMagnitude(delta, 1f);
                    player.SetMoveInput(joystickValue);
                }
            }
        }

        private bool HandleOverlayTap(Vector2 point)
        {
            if (pauseToggleRect.Contains(point))
            {
                AetherMatchManager match = AetherMatchManager.Instance;
                if (match != null && !match.IsMatchOver)
                {
                    pauseMenuOpen = !pauseMenuOpen;
                    shopOpen = false;
                    talentOpen = false;
                    match.SetPaused(pauseMenuOpen);
                }
                return true;
            }
            if (pauseMenuOpen)
            {
                if (resumeRect.Contains(point))
                {
                    pauseMenuOpen = false;
                    if (AetherMatchManager.Instance != null) AetherMatchManager.Instance.SetPaused(false);
                    return true;
                }
                if (qualityRect.Contains(point)) { CycleQualityPreset(); return true; }
                return true;
            }
            if (shopToggleRect.Contains(point))
            {
                shopOpen = !shopOpen;
                talentOpen = false;
                return true;
            }
            if (talentToggleRect.Contains(point))
            {
                talentOpen = !talentOpen;
                shopOpen = false;
                return true;
            }

            if (shopOpen)
            {
                if (!shopPanelRect.Contains(point))
                {
                    shopOpen = false;
                    return false;
                }
                for (int i = 0; i < shopItemRects.Length; i++)
                {
                    if (shopItemRects[i].Contains(point))
                    {
                        if (economy != null && i < AetherItemCatalog.All.Count)
                            economy.TryPurchase(AetherItemCatalog.All[i]);
                        return true;
                    }
                }
                if (economy != null)
                {
                    for (int i = 0; i < sellItemRects.Length && i < economy.Inventory.Count; i++)
                    {
                        if (sellItemRects[i].Contains(point))
                        {
                            AetherItemDefinition item = economy.Inventory[i];
                            if (item != null) economy.TrySell(item.id);
                            return true;
                        }
                    }
                }
                return true;
            }

            if (talentOpen)
            {
                if (!talentPanelRect.Contains(point))
                {
                    talentOpen = false;
                    return false;
                }
                if (talentSystem != null && talentSystem.Selected == null)
                {
                    AetherTalentChoice[] choices = AetherTalentSystem.GetChoices();
                    for (int i = 0; i < talentChoiceRects.Length && i < choices.Length; i++)
                    {
                        if (talentChoiceRects[i].Contains(point))
                        {
                            talentSystem.TrySelect(choices[i]);
                            return true;
                        }
                    }
                }
                return true;
            }
            return false;
        }

        private void OnGUI()
        {
            if (player == null) CachePlayerSystems();
            if (player == null) return;
            RefreshRects();
            EnsureStyles();

            GUI.Box(joystickRect, "MOVE", titleStyle);
            float knobSize = 58f * uiScale;
            Rect knob = new Rect(joystickFinger < 0 ? joystickRect.center.x - knobSize * 0.5f : joystickOrigin.x + joystickValue.x * 46f * uiScale - knobSize * 0.5f,
                joystickFinger < 0 ? joystickRect.center.y - knobSize * 0.5f : joystickOrigin.y - joystickValue.y * 46f * uiScale - knobSize * 0.5f,
                knobSize, knobSize);
            GUI.Box(knob, "", buttonStyle);

            DrawPlayerStatus();
            for (int i = 0; i < abilityRects.Length; i++)
            {
                string label = GetAbilityLabel(i);
#if UNITY_EDITOR || UNITY_STANDALONE
                if (GUI.Button(abilityRects[i], label, buttonStyle)) player.CastAbility(i);
#else
                GUI.Box(abilityRects[i], label, buttonStyle);
#endif
            }
#if UNITY_EDITOR || UNITY_STANDALONE
            if (GUI.Button(attackRect, "BASIC ATTACK", buttonStyle)) player.BasicAttackNearest();
            if (GUI.Button(shopToggleRect, shopOpen ? "CLOSE SHOP" : "SHOP", buttonStyle)) { shopOpen = !shopOpen; talentOpen = false; }
            if (GUI.Button(talentToggleRect, talentOpen ? "CLOSE" : "TALENT", buttonStyle)) { talentOpen = !talentOpen; shopOpen = false; }
            if (GUI.Button(pauseToggleRect, pauseMenuOpen ? "RESUME" : "PAUSE", buttonStyle))
            {
                pauseMenuOpen = !pauseMenuOpen;
                shopOpen = false; talentOpen = false;
                if (AetherMatchManager.Instance != null) AetherMatchManager.Instance.SetPaused(pauseMenuOpen);
            }
#else
            GUI.Box(attackRect, "BASIC ATTACK", buttonStyle);
            GUI.Box(shopToggleRect, shopOpen ? "CLOSE SHOP" : "SHOP", buttonStyle);
            GUI.Box(talentToggleRect, talentOpen ? "CLOSE" : "TALENT", buttonStyle);
            GUI.Box(pauseToggleRect, pauseMenuOpen ? "RESUME" : "PAUSE", buttonStyle);
#endif
            GUI.Label(new Rect(14f * uiScale, 10f * uiScale, 270f * uiScale, 27f * uiScale), "AETHER RIFT  |  OFFLINE 5v5", titleStyle);
            DrawScoreboard();
            DrawMinimap();
            if (shopOpen) DrawShopPanel();
            if (talentOpen) DrawTalentPanel();
            if (pauseMenuOpen) DrawPausePanel();

            if (AetherMatchManager.Instance != null && AetherMatchManager.Instance.IsMatchOver)
            {
                string result = AetherMatchManager.Instance.WinningTeam == AetherTeam.Azure ? "VICTORY" : "DEFEAT";
                GUI.Box(new Rect(Screen.width * 0.5f - 170f * uiScale, Screen.height * 0.5f - 55f * uiScale,
                    340f * uiScale, 110f * uiScale), result + "  |  MATCH COMPLETE", titleStyle);
            }
        }

        private void DrawScoreboard()
        {
            AetherMatchManager match = AetherMatchManager.Instance;
            if (match == null) return;
            int totalSeconds = Mathf.FloorToInt(match.ElapsedSeconds);
            string clock = (totalSeconds / 60).ToString("00") + ":" + (totalSeconds % 60).ToString("00");
            string score = "AZURE  " + match.AzureKills + "  -  " + match.CrimsonKills + "  CRIMSON     " + clock;
            GUI.Label(new Rect(Screen.width * 0.5f - 175f * uiScale, 10f * uiScale,
                350f * uiScale, 27f * uiScale), score, titleStyle);
        }

        private void DrawPausePanel()
        {
            GUI.Box(pausePanelRect, "PAUSED  |  GAME SETTINGS", titleStyle);
            string preset = qualityManager != null ? qualityManager.CurrentPreset.ToString() : "HIGH";
            GUI.Label(new Rect(pausePanelRect.x + 18f * uiScale, pausePanelRect.y + 52f * uiScale,
                pausePanelRect.width - 36f * uiScale, 35f * uiScale),
                "Graphics quality: " + preset, smallStyle);
#if UNITY_EDITOR || UNITY_STANDALONE
            if (GUI.Button(resumeRect, "RESUME MATCH", buttonStyle))
            {
                pauseMenuOpen = false;
                if (AetherMatchManager.Instance != null) AetherMatchManager.Instance.SetPaused(false);
            }
            if (GUI.Button(qualityRect, "CHANGE GRAPHICS", buttonStyle)) CycleQualityPreset();
#else
            GUI.Box(resumeRect, "RESUME MATCH", buttonStyle);
            GUI.Box(qualityRect, "CHANGE GRAPHICS", buttonStyle);
#endif
        }

        private void CycleQualityPreset()
        {
            if (qualityManager == null) qualityManager = FindAnyObjectByType<AetherQualityManager>();
            if (qualityManager == null) return;
            AetherGraphicsPreset next = qualityManager.CurrentPreset == AetherGraphicsPreset.Performance
                ? AetherGraphicsPreset.High
                : qualityManager.CurrentPreset == AetherGraphicsPreset.High
                    ? AetherGraphicsPreset.Ultra : AetherGraphicsPreset.Performance;
            qualityManager.Apply(next);
        }

        private void DrawPlayerStatus()
        {
            if (vitals != null)
                DrawBar(healthRect, vitals.Health01, "HP  " + Mathf.CeilToInt(vitals.CurrentHealth) + " / " + Mathf.CeilToInt(vitals.MaxHealth));
            if (abilities != null)
            {
                float energy01 = abilities.EnergyCapacity <= 0f ? 0f : abilities.CurrentEnergy / abilities.EnergyCapacity;
                DrawBar(energyRect, energy01, "ENERGY  " + Mathf.CeilToInt(abilities.CurrentEnergy) + " / " + Mathf.CeilToInt(abilities.EnergyCapacity));
            }
            if (progression != null)
            {
                string xp = progression.Level >= AetherGameConfig.MaxHeroLevel
                    ? "MAX LEVEL"
                    : "XP " + progression.Experience + " / " + progression.ExperienceToNext;
                GUI.Label(new Rect(16f * uiScale, 42f * uiScale, 240f * uiScale, 22f * uiScale),
                    "LEVEL " + progression.Level + "   " + xp, smallStyle);
            }
            if (economy != null)
                GUI.Label(new Rect(18f * uiScale, 124f * uiScale, 210f * uiScale, 24f * uiScale), "GOLD  " + economy.Gold, titleStyle);
        }

        private void DrawMinimap()
        {
            GUI.Box(minimapRect, "", buttonStyle);
            Rect map = new Rect(minimapRect.x + 7f * uiScale, minimapRect.y + 7f * uiScale,
                minimapRect.width - 14f * uiScale, minimapRect.height - 14f * uiScale);
            Rect laneTop = new Rect(map.x + 5f * uiScale, map.y + 10f * uiScale, map.width - 10f * uiScale, 3f * uiScale);
            Rect laneMid = new Rect(map.x + 5f * uiScale, map.center.y, map.width - 10f * uiScale, 3f * uiScale);
            Rect laneBottom = new Rect(map.x + 5f * uiScale, map.yMax - 13f * uiScale, map.width - 10f * uiScale, 3f * uiScale);
            Color old = GUI.color;
            GUI.color = new Color(0.18f, 0.30f, 0.25f, 1f);
            GUI.Box(map, "");
            GUI.color = new Color(0.72f, 0.70f, 0.55f, 1f);
            GUI.Box(laneTop, ""); GUI.Box(laneMid, ""); GUI.Box(laneBottom, "");
            GUI.color = new Color(0.16f, 0.45f, 0.78f, 1f);
            GUI.Box(new Rect(map.center.x - 2f * uiScale, map.y + 2f * uiScale, 4f * uiScale, map.height - 4f * uiScale), "");

            for (int i = 0; i < minimapUnits.Length; i++)
            {
                AetherUnitVitals unit = minimapUnits[i];
                if (unit == null || !unit.IsAlive || unit.UnitKind == AetherUnitKind.Minion && i % 3 != 0) continue;
                float nx = Mathf.InverseLerp(-48f, 48f, unit.transform.position.x);
                float nz = Mathf.InverseLerp(-34f, 34f, unit.transform.position.z);
                Rect dot = new Rect(map.x + nx * map.width - 2.5f * uiScale,
                    map.yMax - nz * map.height - 2.5f * uiScale, 5f * uiScale, 5f * uiScale);
                GUI.color = unit.Team == AetherTeam.Azure ? new Color(0.25f, 0.72f, 1f, 1f) :
                    unit.Team == AetherTeam.Crimson ? new Color(1f, 0.28f, 0.24f, 1f) : new Color(0.9f, 0.86f, 0.25f, 1f);
                GUI.Box(dot, "");
            }
            GUI.color = old;
            GUI.Label(new Rect(minimapRect.x, minimapRect.y - 18f * uiScale, minimapRect.width, 18f * uiScale), "TACTICAL MAP", smallStyle);
        }

        private void DrawShopPanel()
        {
            GUI.Box(shopPanelRect, "SHOP  |  GOLD " + (economy != null ? economy.Gold : 0), titleStyle);
            IReadOnlyList<AetherItemDefinition> items = AetherItemCatalog.All;
            for (int i = 0; i < shopItemRects.Length && i < items.Count; i++)
            {
                AetherItemDefinition item = items[i];
                string label = item.displayName + "\n" + item.cost + " GOLD  |  " + item.description;
                bool canBuy = economy != null && economy.CanPurchase(item);
#if UNITY_EDITOR || UNITY_STANDALONE
                if (GUI.Button(shopItemRects[i], label, buttonStyle) && canBuy) economy.TryPurchase(item);
#else
                Color old = GUI.color;
                GUI.color = canBuy ? Color.white : new Color(0.68f, 0.68f, 0.68f, 1f);
                GUI.Box(shopItemRects[i], label, buttonStyle);
                GUI.color = old;
#endif
            }

            GUI.Label(new Rect(shopPanelRect.x + 10f * uiScale, shopPanelRect.yMax - 83f * uiScale,
                shopPanelRect.width - 20f * uiScale, 18f * uiScale), "INVENTORY  |  Tap an owned item to sell (60% refund)", smallStyle);
            if (economy == null) return;
            for (int i = 0; i < sellItemRects.Length; i++)
            {
                bool hasItem = i < economy.Inventory.Count;
                string label = hasItem && economy.Inventory[i] != null ? "SELL  " + economy.Inventory[i].displayName : "EMPTY SLOT";
#if UNITY_EDITOR || UNITY_STANDALONE
                if (GUI.Button(sellItemRects[i], label, buttonStyle) && hasItem)
                {
                    AetherItemDefinition item = economy.Inventory[i];
                    if (item != null) economy.TrySell(item.id);
                }
#else
                GUI.Box(sellItemRects[i], label, buttonStyle);
#endif
            }
        }

        private void DrawTalentPanel()
        {
            GUI.Box(talentPanelRect, "TALENT PATH", titleStyle);
            if (talentSystem != null && talentSystem.Selected != null)
            {
                GUI.Label(new Rect(talentPanelRect.x + 12f * uiScale, talentPanelRect.y + 62f * uiScale,
                    talentPanelRect.width - 24f * uiScale, 54f * uiScale),
                    "SELECTED: " + talentSystem.Selected.title + "\n" + talentSystem.Selected.description, smallStyle);
                return;
            }

            AetherTalentChoice[] choices = AetherTalentSystem.GetChoices();
            for (int i = 0; i < talentChoiceRects.Length && i < choices.Length; i++)
            {
                AetherTalentChoice choice = choices[i];
                string label = choice.title + "\n" + choice.path + "  |  " + choice.description;
#if UNITY_EDITOR || UNITY_STANDALONE
                if (GUI.Button(talentChoiceRects[i], label, buttonStyle) && talentSystem != null)
                    talentSystem.TrySelect(choice);
#else
                GUI.Box(talentChoiceRects[i], label, buttonStyle);
#endif
            }
        }

        private void DrawBar(Rect rect, float value, string label)
        {
            GUI.Box(rect, "", buttonStyle);
            Rect fill = new Rect(rect.x + 3f * uiScale, rect.y + 3f * uiScale,
                Mathf.Max(0f, (rect.width - 6f * uiScale) * Mathf.Clamp01(value)), rect.height - 6f * uiScale);
            GUI.Box(fill, "", barLabelStyle);
            GUI.Label(rect, label, smallStyle);
        }

        private string GetAbilityLabel(int slot)
        {
            AetherAbilityDefinition ability = abilities != null ? abilities.GetAbility(slot) : null;
            string name = ability != null && !string.IsNullOrWhiteSpace(ability.displayName)
                ? ability.displayName : (slot == 3 ? "ULTIMATE" : "SKILL " + (slot + 1));
            float cooldown = abilities != null ? abilities.GetCooldownRemaining(slot) : 0f;
            if (cooldown > 0.05f) return name + "\n" + cooldown.ToString("0.0") + "s";
            return name;
        }

        private void RefreshRects()
        {
            float h = Screen.height;
            float w = Screen.width;
            uiScale = Mathf.Clamp(Mathf.Min(w / 960f, h / 540f), 0.62f, 1.15f);
            float joystickSize = 190f * uiScale;
            joystickRect = new Rect(30f * uiScale, h - joystickSize - 30f * uiScale, joystickSize, joystickSize);
            if (joystickFinger < 0) joystickOrigin = joystickRect.center;

            float button = 72f * uiScale;
            float right = w - 20f * uiScale;
            float bottom = h - 20f * uiScale;
            abilityRects = new[]
            {
                new Rect(right - 4.8f * button, bottom - 1.05f * button, button, button),
                new Rect(right - 3.65f * button, bottom - 2.10f * button, button, button),
                new Rect(right - 2.50f * button, bottom - 3.12f * button, button, button),
                new Rect(right - 1.22f * button, bottom - 2.18f * button, 1.22f * button, 1.22f * button)
            };
            attackRect = new Rect(right - 1.22f * button, bottom - 0.82f * button, 1.22f * button, 0.68f * button);
            healthRect = new Rect(18f * uiScale, 70f * uiScale, 250f * uiScale, 24f * uiScale);
            energyRect = new Rect(18f * uiScale, 98f * uiScale, 250f * uiScale, 20f * uiScale);
            shopToggleRect = new Rect(w - 184f * uiScale, 10f * uiScale, 82f * uiScale, 31f * uiScale);
            talentToggleRect = new Rect(w - 96f * uiScale, 10f * uiScale, 86f * uiScale, 31f * uiScale);
            pauseToggleRect = new Rect(w - 276f * uiScale, 10f * uiScale, 84f * uiScale, 31f * uiScale);
            minimapRect = new Rect(w - 190f * uiScale, 66f * uiScale, 172f * uiScale, 116f * uiScale);
            pausePanelRect = new Rect(w * 0.5f - 210f * uiScale, h * 0.5f - 145f * uiScale,
                420f * uiScale, 290f * uiScale);
            resumeRect = new Rect(pausePanelRect.x + 30f * uiScale, pausePanelRect.y + 116f * uiScale,
                pausePanelRect.width - 60f * uiScale, 54f * uiScale);
            qualityRect = new Rect(pausePanelRect.x + 30f * uiScale, pausePanelRect.y + 184f * uiScale,
                pausePanelRect.width - 60f * uiScale, 54f * uiScale);

            float panelWidth = Mathf.Min(500f * uiScale, w - 30f * uiScale);
            shopPanelRect = new Rect(w - panelWidth - 15f * uiScale, 56f * uiScale, panelWidth, 407f * uiScale);
            shopItemRects = new Rect[6];
            float padding = 10f * uiScale;
            float gap = 7f * uiScale;
            float cardWidth = (panelWidth - padding * 2f - gap) * 0.5f;
            float cardHeight = 58f * uiScale;
            for (int i = 0; i < shopItemRects.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                shopItemRects[i] = new Rect(shopPanelRect.x + padding + col * (cardWidth + gap),
                    shopPanelRect.y + 40f * uiScale + row * (cardHeight + gap), cardWidth, cardHeight);
            }
            sellItemRects = new Rect[6];
            float sellGap = 5f * uiScale;
            float sellWidth = (panelWidth - padding * 2f - sellGap * 2f) / 3f;
            for (int i = 0; i < sellItemRects.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                sellItemRects[i] = new Rect(shopPanelRect.x + padding + col * (sellWidth + sellGap),
                    shopPanelRect.yMax - 58f * uiScale + row * 29f * uiScale, sellWidth, 25f * uiScale);
            }

            talentPanelRect = new Rect(w - 410f * uiScale - 15f * uiScale, 56f * uiScale, 410f * uiScale, 210f * uiScale);
            talentChoiceRects = new Rect[3];
            float talentWidth = (talentPanelRect.width - padding * 2f - gap * 2f) / 3f;
            for (int i = 0; i < talentChoiceRects.Length; i++)
                talentChoiceRects[i] = new Rect(talentPanelRect.x + padding + i * (talentWidth + gap),
                    talentPanelRect.y + 65f * uiScale, talentWidth, 105f * uiScale);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null && Mathf.Abs(lastStyleScale - uiScale) < 0.04f) return;
            lastStyleScale = uiScale;
            titleStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(16f * uiScale),
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(12f * uiScale),
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleLeft,
                fontSize = Mathf.RoundToInt(12f * uiScale),
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            barLabelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(0, 0, 0, 0) };
        }
    }
}
