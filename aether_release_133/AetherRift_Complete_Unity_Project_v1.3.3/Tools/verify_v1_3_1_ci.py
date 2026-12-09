from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
checks = {
    "batch hero catalog entry": "CreateCatalogForBatch" in (ROOT / "Assets/AetherRift/Editor/AetherHeroCatalogFactory.cs").read_text(),
    "batch scene entry": "BuildOfflineMatchForBatch" in (ROOT / "Assets/AetherRift/Editor/AetherMatchSceneFactory.cs").read_text(),
    "batch build auto-prepares missing scene": "if (!File.Exists(MatchScenePath))\n                PrepareCompleteProjectCore();" in (ROOT / "Assets/AetherRift/Editor/AetherRiftBuildPipeline.cs").read_text(),
    "APK output resolves from Unity project root": "Directory.GetParent(Application.dataPath).FullName" in (ROOT / "Assets/AetherRift/Editor/AetherRiftBuildPipeline.cs").read_text(),
    "quality acceptance document present": (ROOT / "Docs/QUALITY_AND_ART_ACCEPTANCE_AR.md").exists(),
    "CI build instructions present": (ROOT / "Docs/GITHUB_ACTIONS_BUILD_AR.md").exists(),
}
for label, ok in checks.items():
    print(("PASS" if ok else "FAIL") + ": " + label)
if not all(checks.values()):
    raise SystemExit(1)
print(f"RESULT: PASS — {len(checks)} CI bootstrap checks; Unity compilation not performed.")
