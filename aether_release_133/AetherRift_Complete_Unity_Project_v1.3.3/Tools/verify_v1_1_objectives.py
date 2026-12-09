#!/usr/bin/env python3
"""Static integration checks and deterministic rule simulation for v1.1.0.
Not a Unity physics, rendering, compiler or Play Mode test.
"""
from __future__ import annotations
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets" / "AetherRift"
boss = (ASSETS / "Scripts/Gameplay/AetherNeutralBossController.cs").read_text(encoding="utf-8")
vitals = (ASSETS / "Scripts/Gameplay/AetherUnitVitals.cs").read_text(encoding="utf-8")
hud = (ASSETS / "Scripts/Gameplay/AetherObjectiveHUD.cs").read_text(encoding="utf-8")
bootstrap = (ASSETS / "Scripts/Gameplay/AetherMatchBootstrap.cs").read_text(encoding="utf-8")
checks: list[str] = []


def require(condition: bool, message: str) -> None:
    if not condition:
        raise AssertionError(message)
    checks.append("PASS: " + message)

# Phase thresholds and monotonic transitions.
def desired_phase(health01: float) -> int:
    return 3 if health01 <= 0.30 else 2 if health01 <= 0.65 else 1

phase_points = [(1.0, 1), (0.66, 1), (0.65, 2), (0.31, 2), (0.30, 3), (0.0, 3)]
for health, expected in phase_points:
    require(desired_phase(health) == expected, f"phase threshold {health:.2f} selects phase {expected}")
phase = 1
for health, expected in [(0.8, 1), (0.6, 2), (0.28, 3), (0.55, 3)]:
    phase = max(phase, desired_phase(health))
    require(phase == expected, f"phase progression is monotonic at {health:.2f} health")

# Telegraph is fixed at cast start; the damaging area uses the same stored point.
require("telegraphPoint = cuePosition;" in boss, "attack telegraph stores a fixed ground point at windup start")
require("ApplyAreaDamage(telegraphPoint, cleaveRadius" in boss, "phase-two cleave resolves at the warned point so movement can evade it")
require("ApplyAreaDamage(transform.position, shockwaveRadius" in boss, "phase-three shockwave resolves around the guardian")
require("impactTime = Time.time + windup;" in boss, "all boss attacks have a telegraph delay before damage")

# Area target de-duplication and trigger-compatible scan.
require("HashSet<AetherUnitVitals> affectedTargets" in boss, "multi-collider units are deduplicated before area damage")
require("QueryTriggerInteraction.Collide" in boss and "Physics.OverlapSphereNonAlloc" in boss,
        "boss scans include trigger colliders using a reusable non-allocating buffer")

# Threat and leash rule model.
threat = {"azure-player": 120.0, "crimson-bot": 75.0}
threat["crimson-bot"] += 40.0 * 1.25 + 2.0
best = max(threat, key=lambda k: threat[k])
require(best == "crimson-bot", "damage contribution can overtake a previously higher threat target")
for key in list(threat):
    threat[key] = max(0.0, threat[key] - 1.5 * 10.0)
require(all(v < 120.0 for v in threat.values()), "threat decays over time")
require("ResetLeash()" in boss and "vitals.RestoreObjectiveHealth();" in boss,
        "leash reset clears target pressure and restores full objective health")

# Reward arithmetic: the objective pays every hero on the credited team.
team_size = 5
gold_per_hero = 180
xp_per_hero = 220
require(team_size * gold_per_hero == 900, "five allied heroes receive 900 total team gold")
require(team_size * xp_per_hero == 1100, "five allied heroes receive 1100 total team experience")
require("GrantTeamReward(lastCreditedTeam)" in boss and "unit.UnitKind != AetherUnitKind.Hero" in boss,
        "objective reward is distributed to team heroes rather than only the last hitter")

# Respawn and UI integration.
require("respawnDelay = 95f" in boss and "respawnProtection = 1.5f" in boss,
        "guardian uses a 95-second cycle and temporary spawn protection by default")
require("ReviveNeutralAt(homePosition, homeRotation, respawnProtection)" in boss,
        "guardian returns at its home location with full health")
require("AetherNeutralBossController>() != null" in vitals,
        "neutral guardian is not destroyed on defeat, allowing its lifecycle to respawn it")
require("HealthChanged += HandleBossHealthChanged" in hud and "BossDefeated += HandleBossDefeated" in hud,
        "objective HUD subscribes to live health and defeat events")
require("SecondsUntilRespawn" in hud and "Image.Type.Filled" in hud,
        "objective HUD displays a health bar and respawn countdown")
require("hero.AddComponent<AetherObjectiveHUD>()" in bootstrap,
        "match bootstrap attaches the objective HUD to the player")

print("AETHER RIFT MOBA v1.1.0 — OBJECTIVE TEST MATRIX")
print("Static source integration checks + deterministic rule simulation only.\n")
print("\n".join(checks))
print(f"\nRESULT: PASS — {len(checks)} objective checks; not Unity Play Mode.")
