#!/usr/bin/env bash
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "$0")" && pwd)"
UNITY_EDITOR_PATH="${UNITY_EDITOR_PATH:-/Applications/Unity/Hub/Editor/6000.3.0f1/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$UNITY_EDITOR_PATH" ]]; then
  echo "Unity Editor not found. Set UNITY_EDITOR_PATH to the Unity executable." >&2
  exit 2
fi
mkdir -p "$PROJECT_DIR/Build"
"$UNITY_EDITOR_PATH" -batchmode -quit -projectPath "$PROJECT_DIR" \
  -executeMethod AetherRiftEditor.AetherRiftBuildPipeline.BuildAndroidApkBatch \
  -logFile "$PROJECT_DIR/Build/AndroidBuild.log"
echo "Check Build/Android/AetherRift-MOBA.apk"
