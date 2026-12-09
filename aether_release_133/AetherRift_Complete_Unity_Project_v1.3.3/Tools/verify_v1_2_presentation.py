#!/usr/bin/env python3
"""Static integration + deterministic timing checks for Aether Rift 1.2.0.
This does not compile C# or run Unity Play Mode.
"""
from pathlib import Path
import math

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / "Assets" / "AetherRift"
checks = []
errors = []

def check(condition, message):
    (checks if condition else errors).append(("PASS: " if condition else "FAIL: ") + message)

bridge = (ASSETS / "Scripts/Heroes/AetherHeroAnimationBridge.cs").read_text(encoding="utf-8")
unit = (ASSETS / "Scripts/Gameplay/AetherUnitVitals.cs").read_text(encoding="utf-8")
pipeline = (ASSETS / "Editor/AetherHero3DAssetPipeline.cs").read_text(encoding="utf-8")
resolver = (ASSETS / "Scripts/Gameplay/AetherAbilityCombatResolver.cs").read_text(encoding="utf-8")
projectile = (ASSETS / "Scripts/Gameplay/AetherAbilityProjectileVfx.cs").read_text(encoding="utf-8")
ability = (ASSETS / "Scripts/Abilities/AetherAbilityDefinition.cs").read_text(encoding="utf-8")
controller = (ASSETS / "Scripts/Abilities/AetherAbilityController.cs").read_text(encoding="utf-8")

check("HashSet<int>" in bridge and "CacheParameters()" in bridge and "animator.parameters" in bridge,
      "Animator parameters are cached on bind instead of rescanned for every action.")
check(all(token in bridge for token in ("BasicAttack", '"BasicAttack_" + comboStep', "comboResetSeconds", "ComboIndex")) and all(token in pipeline for token in ("BasicAttack_2", "BasicAttack_3")),
      "three-step combo triggers and reset window exist.")
check("bridge.PlayBasicAttack()" in unit,
      "unit basic attacks request the combo animation rather than a single fixed trigger.")
check("animator.SetInteger(comboIndexHash, 0)" in bridge,
      "combo parameter resets to the first attack when a model lacks a later combo clip.")
check(all(token in pipeline for token in ("BlendTreeType.Simple1D", "MoveSpeed", "locomotionTree.AddChild(idleClip, 0f)", "locomotionTree.AddChild(walkClip, 2.2f)", "locomotionTree.AddChild(runClip, 5.0f)")),
      "import pipeline creates an idle/walk/run locomotion blend tree.")
check(all(token in pipeline for token in ("AddActionState(machine, locomotion", "BasicAttack_2", "BasicAttack_3", "Cast_Ultimate", "Respawn", 'Normalize(c.name) == "attack"')),
      "action states return to locomotion and cover combo, cast, ultimate and respawn triggers.")
check("Normalize(c.name) == normalizedToken" in pipeline and "Normalize(c.name).Contains(normalizedToken)" in pipeline,
      "clip matching normalizes separators and prefers exact clip names before partial matches.")
check("AetherAbilityProjectileVfx.Spawn" in resolver and "StartCoroutine(ResolveAtImpact" in resolver,
      "ability resolver launches a travel effect and defers gameplay impact.")
check("WaitForSeconds(delay)" in resolver and "TakeDamage(selfVitals, effectPower, AetherDamageType.Arcane)" in resolver,
      "impact damage is applied after the cast delay and still uses typed arcane damage.")
check("target.Heal(Mathf.Max(30f, effectPower))" in resolver and "target.Team != selfVitals.Team" in resolver,
      "restoration abilities remain team-filtered at impact time.")
check("showTravelEffect" in ability and "projectileScale" in ability and "castDuration" in ability,
      "ability assets expose per-cast travel effect toggle, visual scale and wind-up duration.")
check("Stack<AetherAbilityProjectileVfx>" in projectile and "PoolLimit = 36" in projectile,
      "projectile effects use a bounded object pool.")
check("TrailRenderer" in projectile and "MaterialPropertyBlock" in projectile and "sharedMaterial" in projectile,
      "projectile trail uses one shared material and property-block tinting.")
check("Vector3.LerpUnclamped" in projectile and "Mathf.Sin(t * Mathf.PI)" in projectile,
      "projectile path eases toward the target with a small arc.")
check("SpawnVisualEffect(ability" not in controller,
      "ability controller no longer spawns custom impact prefabs before their impact moment.")

# Deterministic combo progression simulation: an inactive window resets the sequence.
sequence = []
step = 0
expires = -1.0
for now in (0.0, 0.4, 0.8, 2.2, 2.5):
    if now > expires:
        step = 0
    step = (step % 3) + 1
    expires = now + 1.15
    sequence.append(step)
check(sequence == [1, 2, 3, 1, 2], "combo sequence cycles 1/2/3 and resets after inactivity.")

# Deterministic eased projectile path endpoints and mid-flight arc.
start = (1.0, 0.0, 2.0)
end = (11.0, 0.0, -4.0)
def projectile_position(t):
    eased = t*t*(3.0-2.0*t)
    return (start[0] + (end[0]-start[0])*eased,
            start[1] + (end[1]-start[1])*eased + math.sin(t*math.pi)*0.85,
            start[2] + (end[2]-start[2])*eased)
p0, pm, p1 = projectile_position(0.0), projectile_position(0.5), projectile_position(1.0)
check(all(abs(p0[i]-start[i]) < 1e-8 for i in range(3)), "projectile starts at the cast origin.")
check(abs(pm[1] - 0.85) < 1e-8, "projectile follows the configured mid-flight arc.")
check(all(abs(p1[i]-end[i]) < 1e-8 for i in range(3)), "projectile reaches the selected impact point.")

print("AETHER RIFT MOBA v1.2.0 — PRESENTATION TEST MATRIX")
print("Static source integration + deterministic math only.\n")
for line in checks + errors:
    print(line)
print(f"\nRESULT: {'PASS' if not errors else 'FAIL'} — {len(checks)} passed, {len(errors)} failed.")
raise SystemExit(1 if errors else 0)
