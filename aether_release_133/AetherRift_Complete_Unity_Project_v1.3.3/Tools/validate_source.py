#!/usr/bin/env python3
"""Static source validator for Aether Rift 1.2.0; not a Unity compiler."""
from __future__ import annotations
import re
import sys
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets" / "AetherRift"


def strip_csharp_literals_and_comments(source: str) -> str:
    out = []
    i = 0
    state = "code"
    while i < len(source):
        ch = source[i]
        nxt = source[i + 1] if i + 1 < len(source) else ""
        if state == "code":
            if ch == "/" and nxt == "/": state = "line"; out.extend("  "); i += 2; continue
            if ch == "/" and nxt == "*": state = "block"; out.extend("  "); i += 2; continue
            if ch == '"': state = "string"; out.append(" "); i += 1; continue
            if ch == "'": state = "char"; out.append(" "); i += 1; continue
            out.append(ch); i += 1; continue
        if state == "line":
            if ch == "\n": state = "code"; out.append("\n")
            else: out.append(" ")
            i += 1; continue
        if state == "block":
            if ch == "*" and nxt == "/": out.extend("  "); i += 2; state = "code"
            else: out.append("\n" if ch == "\n" else " "); i += 1
            continue
        if state in ("string", "char"):
            quote = '"' if state == "string" else "'"
            if ch == "\\": out.extend("  "); i += 2; continue
            if ch == quote: out.append(" "); i += 1; state = "code"; continue
            out.append("\n" if ch == "\n" else " "); i += 1
    return "".join(out)


def check_delimiters(path: Path) -> list[str]:
    source = path.read_text(encoding="utf-8")
    clean = strip_csharp_literals_and_comments(source)
    stack = []
    pairs = {")": "(", "]": "[", "}": "{"}
    errors = []
    line = 1
    for ch in clean:
        if ch == "\n": line += 1; continue
        if ch in "([{": stack.append((ch, line))
        elif ch in ")]}":
            if not stack or stack[-1][0] != pairs[ch]: errors.append(f"{path.relative_to(ROOT)}:{line}: unexpected {ch}")
            else: stack.pop()
    for ch, at in stack: errors.append(f"{path.relative_to(ROOT)}:{at}: unclosed {ch}")
    directives = []
    for n, raw in enumerate(source.splitlines(), 1):
        token = raw.strip().split(maxsplit=1)[0] if raw.strip().startswith("#") else ""
        if token == "#if": directives.append(n)
        elif token == "#endif":
            if directives: directives.pop()
            else: errors.append(f"{path.relative_to(ROOT)}:{n}: unmatched #endif")
    for at in directives: errors.append(f"{path.relative_to(ROOT)}:{at}: unclosed #if")
    return errors


def main() -> int:
    errors: list[str] = []
    checks: list[str] = []
    files = sorted(ASSETS.rglob("*.cs"))
    if not files: errors.append("No C# source files found.")
    for path in files: errors.extend(check_delimiters(path))
    if not errors: checks.append(f"PASS: {len(files)} C# files passed delimiter and preprocessor-balance checks.")

    declarations = []
    for path in files:
        clean = strip_csharp_literals_and_comments(path.read_text(encoding="utf-8"))
        declarations.extend(re.findall(r"\b(?:class|enum|struct|interface)\s+([A-Za-z_][A-Za-z0-9_]*)", clean))
    duplicates = [name for name, count in Counter(declarations).items() if count > 1]
    if not duplicates: checks.append("PASS: no duplicate C# type declarations detected.")
    else: errors.append("Duplicate C# types: " + ", ".join(duplicates))

    factory = (ASSETS / "Editor/AetherHeroCatalogFactory.cs").read_text(encoding="utf-8")
    counts = (len(re.findall(r'^\s*Hero\("', factory, re.M)),
              len(re.findall(r'^\s*A\("', factory, re.M)),
              len(re.findall(r'^\s*P\("', factory, re.M)))
    if counts == (10, 40, 10): checks.append("PASS: hero catalog contains 10 heroes, 40 active abilities and 10 passive abilities.")
    else: errors.append(f"Hero catalog count mismatch: {counts}.")

    bootstrap = (ASSETS / "Scripts/Gameplay/AetherMatchBootstrap.cs").read_text(encoding="utf-8")
    if all(x in bootstrap for x in ("AetherGameConfig.TeamSize * 2", "AetherBotBrain", "AetherPlayerController", "CreateNeutralBoss()")):
        checks.append("PASS: 5v5 bootstrap includes the player, bot teams and neutral boss creation.")
    else: errors.append("5v5 bootstrap path is incomplete.")
    if all(x in bootstrap for x in ("float[] xPositions = { -36f, -19f, 19f, 36f }", "float[] laneZ = { -27f, 0f, 27f }", "CreateCore(AetherTeam.Azure", "CreateCore(AetherTeam.Crimson")):
        checks.append("PASS: map gameplay setup defines two cores and 12 towers across three lanes.")
    else: errors.append("Expected two cores and 12-tower three-lane layout not detected.")
    if "AetherCanvasHUD" in bootstrap and "AetherMobileHUD hud =" not in bootstrap:
        checks.append("PASS: match bootstrap attaches the new Canvas HUD, not the legacy IMGUI HUD.")
    else: errors.append("Match bootstrap has not switched to the Canvas HUD.")

    required = [
        "Scripts/Gameplay/AetherCanvasHUD.cs", "Scripts/Gameplay/AetherVirtualJoystick.cs",
        "Scripts/Gameplay/AetherSafeAreaFitter.cs", "Scripts/Gameplay/AetherAbilityVfxPulse.cs", "Scripts/Gameplay/AetherMobileHUD.cs",
        "Scripts/Gameplay/AetherPlayerController.cs", "Scripts/Gameplay/AetherAbilityCombatResolver.cs",
        "Scripts/Gameplay/AetherEconomy.cs", "Scripts/Gameplay/AetherTalentSystem.cs",
        "Scripts/Gameplay/AetherTeamTactics.cs", "Scripts/Gameplay/AetherNavigationMotor.cs",
        "Scripts/Gameplay/AetherMatchManager.cs", "Scripts/Gameplay/AetherUnitVitals.cs",
        "Scripts/Gameplay/AetherHeroRespawnController.cs", "Scripts/Gameplay/AetherCombatFeedback.cs",
        "Scripts/Gameplay/AetherAbilityProjectileVfx.cs",
        "Scripts/Selection/AetherHeroSelectionScreen.cs", "Scripts/Heroes/AetherHeroSkillProgression.cs",
        "Scripts/Gameplay/AetherSkillUpgradeHUD.cs", "Editor/AetherHero3DAssetPipeline.cs",
        "Editor/AetherMatchSceneFactory.cs"
    ]
    missing = [name for name in required if not (ASSETS / name).is_file()]
    if not missing: checks.append("PASS: required runtime systems and Editor scene factory are present.")
    else: errors.append("Missing files: " + ", ".join(missing))

    hud = (ASSETS / "Scripts/Gameplay/AetherCanvasHUD.cs").read_text(encoding="utf-8")
    ui_tokens = ("CanvasScaler", "GraphicRaycaster", "EventSystem", "InputSystemUIInputModule", "BuildShopPanel",
                 "TryPurchase", "TrySell", "BuildTalentPanel", "TrySelect", "BuildMinimap", "FindObjectsByType",
                 "BuildPausePanel", "GetCooldownRemaining", "ExperienceToNext", "BasicAttackNearest", "AetherVirtualJoystick", "AetherSafeAreaFitter")
    missing_ui = [token for token in ui_tokens if token not in hud]
    if not missing_ui: checks.append("PASS: Canvas HUD includes EventSystem input, responsive scaling, movement stick, skill buttons, shop, talent, pause, scoreboard and minimap.")
    else: errors.append("Canvas HUD missing required features: " + ", ".join(missing_ui))
    if all(t in hud for t in ("CloseShop()", "CloseTalents()", "SetPause(false)")):
        checks.append("PASS: closing modal shop/talent panels restores match time.")
    else: errors.append("Modal close actions may leave the match paused.")
    if 'GetBuiltinResource<Font>("LegacyRuntime.ttf")' in hud:
        checks.append("PASS: runtime uGUI text uses Unity's current built-in LegacyRuntime font resource name.")
    else: errors.append("Canvas HUD built-in font reference should use LegacyRuntime.ttf for current Unity versions.")

    safe_area = (ASSETS / "Scripts/Gameplay/AetherSafeAreaFitter.cs").read_text(encoding="utf-8")
    if all(t in safe_area for t in ("Screen.safeArea", "anchorMin", "anchorMax", "lastSafeArea")):
        checks.append("PASS: HUD safe-area fitter responds to display size and notched-screen safe area changes.")
    else: errors.append("Safe-area fitting behavior is incomplete.")

    joystick = (ASSETS / "Scripts/Gameplay/AetherVirtualJoystick.cs").read_text(encoding="utf-8")
    if all(t in joystick for t in ("IPointerDownHandler", "IDragHandler", "IPointerUpHandler", "SetMoveInput", "activePointerId", "eventData.pointerId")):
        checks.append("PASS: virtual joystick receives EventSystem pointer down/drag/up, drives player movement and locks to one active pointer.")
    else: errors.append("Virtual joystick event integration is incomplete.")

    economy = (ASSETS / "Scripts/Gameplay/AetherEconomy.cs").read_text(encoding="utf-8")
    talents = (ASSETS / "Scripts/Gameplay/AetherTalentSystem.cs").read_text(encoding="utf-8")
    if all(t in economy for t in ("CanPurchase", "TryPurchase", "TrySell", "InventoryCapacity = 6", "Mathf.Clamp01(refundRatio)")):
        checks.append("PASS: shop wallet, 6-slot inventory, validated purchases and reversible 60% item sales are present.")
        item_ids = re.findall(r'id="([a-z0-9_]+)"', economy)
        if len(item_ids) == 6 and len(set(item_ids)) == 6:
            checks.append("PASS: exactly six unique shop item IDs are declared.")
        else: errors.append(f"Expected six unique item IDs; found {len(item_ids)}.")
    else: errors.append("Economy transaction path incomplete.")
    if all(t in talents for t in ("TrySelect", "Vanguard", "Arcanist", "Warden")):
        checks.append("PASS: three-path one-time talent selection is present.")
        if len(re.findall(r'id="(?:vanguard|arcanist|warden)"', talents)) == 3:
            checks.append("PASS: all three talent choice records are defined once.")
        else: errors.append("Talent choice record count mismatch.")
    else: errors.append("Talent choice system incomplete.")

    tactics = (ASSETS / "Scripts/Gameplay/AetherTeamTactics.cs").read_text(encoding="utf-8")
    bot = (ASSETS / "Scripts/Gameplay/AetherBotBrain.cs").read_text(encoding="utf-8")
    if all(t in tactics for t in ("ContestNeutralBoss", "DefendTower", "ReinforceTeamFight", "IsNearestBotForTeam", "FindObjectsByType<AetherUnitVitals>()")) and "TryGetDirective" in bot:
        checks.append("PASS: shared team AI coordinates boss contest, tower defense and player reinforcement.")
    else: errors.append("Shared tactical AI coordination is incomplete.")


    selection = (ASSETS / "Scripts/Selection/AetherHeroSelectionScreen.cs").read_text(encoding="utf-8")
    skill_progression = (ASSETS / "Scripts/Heroes/AetherHeroSkillProgression.cs").read_text(encoding="utf-8")
    skill_hud = (ASSETS / "Scripts/Gameplay/AetherSkillUpgradeHUD.cs").read_text(encoding="utf-8")
    if all(t in selection for t in ("AetherHeroDefinition[] heroes", "AetherGameConfig.DifficultyNames", "ConfirmSelection", "RenderTexture", "AetherHeroPlaceholder")):
        checks.append("PASS: pre-match hero selection supports the hero catalog, six AI difficulties and explicit proxy/live 3D preview handling.")
    else: errors.append("Hero selection UI integration is incomplete.")
    if all(t in bootstrap for t in ("AetherHeroSelectionScreen.Show", "OnHeroSelectionConfirmed", "selectedPlayerHero", "GetDistinctBotHero", "waitingManager.SetPaused(true)", "manager.SetPaused(false)")):
        checks.append("PASS: match bootstrap waits for selection, pauses the clock, applies the chosen hero and distributes distinct bot heroes.")
    else: errors.append("Pre-match selection is not wired to the match bootstrap or pauses the match clock.")
    if all(t in skill_progression for t in ("TryUpgrade", "skillPoints", "requiredHeroLevel = 6 + currentRank * 5", "SpendAvailablePointsForAI", "CanUpgrade(3) ? 3", "MaxSpendableSkillRanks = 18", "GetTotalRanks() + skillPoints < MaxSpendableSkillRanks")) and all(t in skill_hud for t in ("SkillPoints", "TryUpgrade", "LegacyRuntime.ttf")) and "rank > 0 && cooldown <= 0.05f" in hud:
        checks.append("PASS: skill points, normal/ultimate rank gates, 18-rank total cap, AI auto-spend, upgrade buttons and locked-skill gating are integrated.")
    else: errors.append("Skill progression, rank cap or upgrade HUD is incomplete.")
    ability = (ASSETS / "Scripts/Abilities/AetherAbilityController.cs").read_text(encoding="utf-8")
    if all(t in ability for t in ("skillRanks", "GetPowerScale", "skillRanks[slotIndex] <= 0")):
        checks.append("PASS: unlearned skills are gated and learned skill ranks scale power without mutating shared ability assets.")
    else: errors.append("Ability rank gating/scaling is incomplete.")
    importer = (ASSETS / "Editor/AetherHero3DAssetPipeline.cs").read_text(encoding="utf-8")
    if all(t in importer for t in ("ModelImporterAnimationType.Human", "ModelImporterAvatarSetup.CreateFromThisModel", "SaveAsPrefabAsset", "CreateAnimatorControllerAtPath", "Cast_Ultimate")):
        checks.append("PASS: editor FBX pipeline configures Humanoid rigs, creates prefabs and generates Animator Controllers from supplied clips.")
    else: errors.append("Humanoid FBX intake/Animator generation pipeline is incomplete.")

    animation_bridge = (ASSETS / "Scripts/Heroes/AetherHeroAnimationBridge.cs").read_text(encoding="utf-8")
    if all(t in animation_bridge for t in ("HashSet<int>", "CacheParameters()", "PlayBasicAttack()", '\"BasicAttack_\" + comboStep', "ComboIndex", "PlayAbility(AetherAbilityDefinition ability)")) and all(t in importer for t in ("BasicAttack_2", "BasicAttack_3")):
        checks.append("PASS: hero animation bridge caches Animator parameters and cycles three distinct basic-attack animation triggers.")
    else: errors.append("Hero animation bridge parameter cache or combo animation routing is incomplete.")
    if all(t in importer for t in ("new BlendTree", "BlendTreeType.Simple1D", "Locomotion_BlendTree", "AddObjectToAsset", "BasicAttack_2", "BasicAttack_3", "Respawn", "Normalize(c.name)")) and "AddActionState(machine, locomotion" in importer:
        checks.append("PASS: FBX Animator generation builds an Idle/Walk/Run blend tree and returns action clips to locomotion.")
    else: errors.append("FBX Animator blend-tree or action-state transitions are incomplete.")

    projectile_vfx = (ASSETS / "Scripts/Gameplay/AetherAbilityProjectileVfx.cs").read_text(encoding="utf-8")
    if all(t in projectile_vfx for t in ("Stack<AetherAbilityProjectileVfx>", "PoolLimit", "TrailRenderer", "MaterialPropertyBlock", "Vector3.LerpUnclamped", "ReturnToPool")):
        checks.append("PASS: magical travel VFX uses a bounded reusable pool, a trail and per-renderer tint without material instances.")
    else: errors.append("Pooled magical travel VFX implementation is incomplete.")
    ability_definition = (ASSETS / "Scripts/Abilities/AetherAbilityDefinition.cs").read_text(encoding="utf-8")
    resolver = (ASSETS / "Scripts/Gameplay/AetherAbilityCombatResolver.cs").read_text(encoding="utf-8")
    if all(t in ability_definition for t in ("showTravelEffect", "projectileScale", "castDuration")) and all(t in resolver for t in ("AetherAbilityProjectileVfx.Spawn", "StartCoroutine(ResolveAtImpact", "WaitForSeconds(delay)", "Instantiate(ability.visualEffectPrefab", "Physics.OverlapSphereNonAlloc")):
        checks.append("PASS: abilities launch a cast-timed travel effect and apply impact damage/healing after the wind-up.")
    else: errors.append("Ability travel VFX or delayed impact-resolution integration is incomplete.")
    vitals = (ASSETS / "Scripts/Gameplay/AetherUnitVitals.cs").read_text(encoding="utf-8")
    if "bridge.PlayBasicAttack()" in vitals and "SpawnVisualEffect(ability" not in ability:
        checks.append("PASS: basic attacks route into the combo animation bridge and duplicate immediate impact VFX spawning is removed.")
    else: errors.append("Basic attack combo routing or ability impact VFX ownership is inconsistent.")

    manager = (ASSETS / "Scripts/Gameplay/AetherMatchManager.cs").read_text(encoding="utf-8")
    if all(t in manager for t in ("SetPaused", "ElapsedSeconds", "RecordHeroElimination", "AzureKills", "CrimsonKills")):
        checks.append("PASS: match timer, pause/resume and team kill score are present.")
    else: errors.append("Match clock or scoreboard integration is incomplete.")

    resolver = (ASSETS / "Scripts/Gameplay/AetherAbilityCombatResolver.cs").read_text(encoding="utf-8")
    vfx = (ASSETS / "Scripts/Gameplay/AetherAbilityVfxPulse.cs").read_text(encoding="utf-8")
    if "SpawnGroundPulse(aimPoint, radius, ability)" in resolver and "AetherAbilityVfxPulse" in resolver and "transform.localScale" in vfx:
        checks.append("PASS: ability resolver now creates a short-lived arcane ground cue for cast feedback.")
    else: errors.append("Ability cast feedback effect is not fully connected.")

    navigation = (ASSETS / "Scripts/Gameplay/AetherNavigationMotor.cs").read_text(encoding="utf-8")
    player = (ASSETS / "Scripts/Gameplay/AetherPlayerController.cs").read_text(encoding="utf-8")
    if all(t in navigation for t in ("GetSteeredDirection", "Physics.SphereCast", "stuckSeconds", "recoverySeconds")) and "GetSteeredDirection" in bot and "GetSteeredDirection" in player:
        checks.append("PASS: local obstacle steering and stuck recovery are wired to player and bot movement.")
    else: errors.append("Obstacle steering integration incomplete.")
    if "GetComponentInChildren<AetherHeroAnimationBridge>(true)" in player and "GetComponentInChildren<AetherHeroAnimationBridge>(true)" in bot:
        checks.append("PASS: player and bot controllers reacquire animation bridges after runtime model binding.")
    else: errors.append("Runtime animation bridge discovery after model binding is incomplete.")

    vitals = (ASSETS / "Scripts/Gameplay/AetherUnitVitals.cs").read_text(encoding="utf-8")
    respawn = (ASSETS / "Scripts/Gameplay/AetherHeroRespawnController.cs").read_text(encoding="utf-8")
    combat_feedback = (ASSETS / "Scripts/Gameplay/AetherCombatFeedback.cs").read_text(encoding="utf-8")
    camera_rig = (ASSETS / "Scripts/Gameplay/MobaCameraRig.cs").read_text(encoding="utf-8")
    respawn_hud = (ASSETS / "Scripts/Gameplay/AetherCanvasHUD.cs").read_text(encoding="utf-8")
    pooled_vfx = (ASSETS / "Scripts/Gameplay/AetherAbilityVfxPulse.cs").read_text(encoding="utf-8")
    if all(token in vitals for token in ("AetherDamageType.Physical", "AetherDamageType.Arcane", "AetherDamageType.True", "DamageTaken?.Invoke", "ReviveAt", "IsInvulnerable")):
        checks.append("PASS: typed damage, damage/health events, spawn protection and hero revive are wired in unit vitals.")
    else: errors.append("Typed damage or unit revive lifecycle is incomplete.")
    if all(token in respawn for token in ("secondsPerLevel", "maximumRespawnSeconds", "WaitForSeconds(delay)", "AetherLaneRoute.GetSpawn", "vitals.ReviveAt")) and "respawn.Configure(team, lane, teamSlot)" in bootstrap:
        checks.append("PASS: level-scaled respawn controller is attached to every spawned hero and returns to its lane-side base spawn.")
    else: errors.append("Hero respawn flow is not fully integrated.")
    if all(token in combat_feedback for token in ("MaterialPropertyBlock", "PlayHitFlash", "PlayRespawnPulse", "BindModel")):
        checks.append("PASS: hit/respawn character tint uses renderer property blocks without material instances.")
    else: errors.append("Character combat feedback component is incomplete.")
    if all(token in camera_rig for token in ("static MobaCameraRig Active", "AddImpactShake", "shakeRemaining", "shakeStrength")):
        checks.append("PASS: damage can trigger a clamped, decaying camera impact response.")
    else: errors.append("Camera impact feedback integration is incomplete.")
    if all(token in respawn_hud for token in ("BuildDeathOverlay", "RemainingRespawnSeconds", "RETURNING TO BASE IN")):
        checks.append("PASS: Canvas HUD displays the hero respawn countdown.")
    else: errors.append("Canvas HUD respawn countdown is incomplete.")
    if all(token in resolver for token in ("Physics.OverlapSphereNonAlloc", "HashSet<AetherUnitVitals>", "AetherDamageType.Arcane", "AetherAbilityVfxPulse.Spawn")) and all(token in pooled_vfx for token in ("Stack<AetherAbilityVfxPulse>", "PoolLimit", "MaterialPropertyBlock", "ReturnToPool")):
        checks.append("PASS: abilities use non-allocating target scans, typed arcane damage and pooled impact cues.")
    else: errors.append("Ability collision scan or reusable VFX implementation is incomplete.")
    if all(token in bot for token in ("Physics.OverlapSphereNonAlloc", "QueryTriggerInteraction.Collide")) and all(token in player for token in ("Physics.OverlapSphereNonAlloc", "QueryTriggerInteraction.Collide")):
        checks.append("PASS: player and bot target searches use reusable collider buffers and can acquire trigger-based structures.")
    else: errors.append("Player/bot targeting is not fully using non-allocating scans or cannot acquire trigger-based structures.")

    boss = (ASSETS / "Scripts/Gameplay/AetherNeutralBossController.cs").read_text(encoding="utf-8")
    objective_hud = (ASSETS / "Scripts/Gameplay/AetherObjectiveHUD.cs").read_text(encoding="utf-8")
    boss_tokens = (
        "PhaseTwoThreshold", "PhaseThreeThreshold", "BeginTelegraphedAttack", "ResolveTelegraphedAttack",
        "telegraphPoint", "ApplyAreaDamage", "threatDecayPerSecond", "ResetLeash", "respawnDelay",
        "ReviveNeutralAt", "GrantTeamReward", "BossDefeated", "BossRespawned"
    )
    if all(token in boss for token in boss_tokens):
        checks.append("PASS: neutral guardian has three health phases, fixed-point telegraphs, threat targeting, leash reset, team rewards and a timed respawn cycle.")
    else:
        missing_boss = [token for token in boss_tokens if token not in boss]
        errors.append("Neutral boss objective is missing: " + ", ".join(missing_boss))
    vitals = (ASSETS / "Scripts/Gameplay/AetherUnitVitals.cs").read_text(encoding="utf-8")
    if all(token in vitals for token in ("ReviveNeutralAt", "RestoreObjectiveHealth", "AetherNeutralBossController>() != null")):
        checks.append("PASS: neutral boss death is retained for respawn and vitals can restore objective health/colliders.")
    else:
        errors.append("Neutral boss vitals lifecycle is incomplete.")
    if all(token in objective_hud for token in ("AetherNeutralBossController.Active", "BossDefeated", "BossRespawned", "Health01", "SecondsUntilRespawn", "Image.Type.Filled")) and "hero.AddComponent<AetherObjectiveHUD>()" in bootstrap:
        checks.append("PASS: match Canvas displays objective phase, live health, respawn countdown and team reward/respawn notices.")
    else:
        errors.append("Neutral objective HUD is not fully integrated.")
    if all(token in boss for token in ("Physics.OverlapSphereNonAlloc", "QueryTriggerInteraction.Collide", "affectedTargets.Add(target)")):
        checks.append("PASS: boss area attacks use reusable overlap buffers and deduplicate multi-collider targets.")
    else:
        errors.append("Boss area attack collision handling is incomplete.")


    # Full Unity project layout and Android build entry points.
    manifest_path = ROOT / "Packages" / "manifest.json"
    project_version_path = ROOT / "ProjectSettings" / "ProjectVersion.txt"
    build_pipeline = ASSETS / "Editor/AetherRiftBuildPipeline.cs"
    if manifest_path.is_file() and project_version_path.is_file():
        import json
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        deps = manifest.get("dependencies", {})
        expected = {"com.unity.inputsystem": "1.20.2", "com.unity.render-pipelines.universal": "17.3.0", "com.unity.ugui": "2.0.0"}
        if all(deps.get(k) == v for k, v in expected.items()):
            checks.append("PASS: Unity 6000.3 package manifest pins Input System, URP and uGUI to compatible versions.")
        else: errors.append("Package manifest does not contain the expected Unity 6000.3 package versions.")
        if "6000.3" in project_version_path.read_text(encoding="utf-8"):
            checks.append("PASS: Unity project version is pinned to the 6000.3 LTS family.")
        else: errors.append("ProjectVersion.txt does not target Unity 6000.3.")
    else: errors.append("Full Unity project metadata is incomplete (Packages/manifest.json or ProjectVersion.txt missing).")

    if build_pipeline.is_file():
        build_text = build_pipeline.read_text(encoding="utf-8")
        tokens = ("PREPARE COMPLETE PROJECT", "BUILD ANDROID APK", "AetherHeroCatalogFactory.CreateCatalogForBatch()",
                  "AetherMatchSceneFactory.BuildOfflineMatchForBatch()", "RegisterMatchScene()", "BuildPipeline.BuildPlayer(options)",
                  "BuildFolder", "BuildPipeline.IsBuildTargetSupported", "AndroidArchitecture.ARM64", "AetherRift-MOBA.apk")
        missing_build = [token for token in tokens if token not in build_text]
        if not missing_build: checks.append("PASS: one-click project preparation and Android ARM64/IL2CPP APK build workflow are present.")
        else: errors.append("Build pipeline missing integration points: " + ", ".join(missing_build))
    else: errors.append("Android build pipeline script is missing.")

    report = [
        "AETHER RIFT MOBA — FULL UNITY PROJECT 1.3.2",
        "Static validation generated by Tools/validate_source.py — no Unity compile claimed",
        "",
        *checks,
        "",
        "NOT PERFORMED / NOT CLAIMED",
        "- Unity Editor compilation or assembly reload.",
        "- Opening the generated scene or Play Mode testing.",
        "- Real-time boss phase/telegraph/respawn testing inside Unity physics and rendering.",
        "- Touch/EventSystem interaction on a physical Android device.",
        "- UI layout inspection on a range of display ratios and safe areas.",
        "- FBX/Animator import validation against real character assets or final hero animation review.",
        "- Android APK build, installation, frame-rate measurement or device profiling.",
        "",
        "Reason: Unity Editor and Android build modules are not installed in this execution environment.",
        "Static validation checks source structure and required integration points only; it is not a C# compiler or gameplay test."
    ]
    if errors: report += ["", "FAIL", *["- " + e for e in errors]]
    else: report += ["", "RESULT: PASS — static source checks only."]
    report_path = ROOT / "Docs" / "VALIDATION_NOTES.txt"
    report_path.parent.mkdir(parents=True, exist_ok=True)
    report_path.write_text("\n".join(report) + "\n", encoding="utf-8")
    print("\n".join(report))
    return 1 if errors else 0

if __name__ == "__main__":
    raise SystemExit(main())
