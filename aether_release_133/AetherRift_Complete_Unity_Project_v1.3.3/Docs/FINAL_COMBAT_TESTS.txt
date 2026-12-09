AETHER RIFT MOBA v1.0.0 — COMBAT TEST MATRIX
Static structural checks + deterministic rule math only.

PASS: physical/arcane/true damage, health events, death and revive lifecycle are defined.
PASS: level-scaled respawn, countdown, spawn protection and base return are implemented.
PASS: all ten hero instances receive respawn and combat-feedback components.
PASS: ability area checks are non-allocating, de-duplicated and apply arcane damage with pooled cues.
PASS: character hit/respawn tint uses cached renderer property blocks rather than runtime materials.
PASS: Canvas HUD includes live hero respawn countdown overlay.
PASS: ability energy and cooldowns restore on respawn.
PASS: camera has a bounded, decaying damage-impact shake.
PASS: ability ground cues reuse pooled GameObjects and a shared material/property block.
PASS: deterministic damage math checks (physical, arcane and true damage).
PASS: deterministic level-scaled respawn-delay checks (levels 1, 20 and cap).

RESULT: PASS — does not replace Unity compilation or Play Mode.
