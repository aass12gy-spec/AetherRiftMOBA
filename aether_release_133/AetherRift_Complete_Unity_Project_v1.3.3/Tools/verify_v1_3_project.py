#!/usr/bin/env python3
"""Project packaging checks for Aether Rift 1.3.2. Does not compile Unity C#."""
from __future__ import annotations
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
errors: list[str] = []
checks: list[str] = []

required_paths = [
    "Assets/AetherRift/Editor/AetherRiftBuildPipeline.cs",
    "Assets/AetherRift/Editor/AetherHeroCatalogFactory.cs",
    "Assets/AetherRift/Editor/AetherMatchSceneFactory.cs",
    "Assets/AetherRift/Scripts/Gameplay/AetherMatchBootstrap.cs",
    "Packages/manifest.json",
    "ProjectSettings/ProjectVersion.txt",
    "ProjectSettings/EditorBuildSettings.asset",
    "Docs/BUILD_AND_DELIVERY_AR.md",
    "Docs/ASSET_CREDITS_AND_LICENSES_AR.md",
    "build_android_windows.bat",
    "build_android_unix.sh",
]
missing = [p for p in required_paths if not (ROOT / p).is_file()]
if not missing:
    checks.append(f"PASS: all {len(required_paths)} full-project and delivery files exist.")
else:
    errors.append("Missing project files: " + ", ".join(missing))

try:
    manifest = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf-8"))
    deps = manifest["dependencies"]
    expected = {
        "com.unity.inputsystem": "1.20.2",
        "com.unity.render-pipelines.universal": "17.3.0",
        "com.unity.ugui": "2.0.0",
    }
    if all(deps.get(k) == v for k, v in expected.items()):
        checks.append("PASS: package manifest JSON is valid and uses Unity 6000.3-compatible pinned package versions.")
    else:
        errors.append("Package version mismatch in manifest.json.")
except Exception as exc:
    errors.append(f"Invalid package manifest JSON: {exc}")

version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
if re.search(r"m_EditorVersion:\s*6000\.3\.", version):
    checks.append("PASS: project version targets Unity 6.3 LTS family (6000.3).")
else:
    errors.append("ProjectVersion.txt does not target 6000.3.")

build = (ROOT / "Assets/AetherRift/Editor/AetherRiftBuildPipeline.cs").read_text(encoding="utf-8")
for token in (
    "PREPARE COMPLETE PROJECT", "BUILD ANDROID APK", "AetherHeroCatalogFactory.CreateCatalogForBatch()",
    "AetherMatchSceneFactory.BuildOfflineMatchForBatch()", "BuildPipeline.BuildPlayer(options)",
    "BuildFolder", "AetherRift-MOBA.apk", "AndroidArchitecture.ARM64", "ScriptingImplementation.IL2CPP"
):
    if token not in build:
        errors.append(f"Build pipeline token missing: {token}")
if not errors:
    checks.append("PASS: batch-safe hero catalog and scene generation plus Android ARM64/IL2CPP BuildPlayer path are wired.")

readme = (ROOT / "README_AR.md").read_text(encoding="utf-8")
if all(token in readme for token in ("فتح مجلد المشروع في Unity Hub", "00 - PREPARE COMPLETE PROJECT", "06 - BUILD ANDROID APK", "ليست APK")):
    checks.append("PASS: Arabic start guide describes opening the Unity project, preparing the match, and building APK.")
else:
    errors.append("README does not explain the complete project flow or APK limitations clearly.")

print("AETHER RIFT 1.3.2 PROJECT CHECKS")
for item in checks:
    print(item)
for item in errors:
    print("FAIL: " + item)
print(f"RESULT: {'PASS' if not errors else 'FAIL'} — {len(checks)} passed, {len(errors)} failed.")
raise SystemExit(0 if not errors else 1)
