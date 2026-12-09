@echo off
setlocal
set "PROJECT_DIR=%~dp0"
if defined UNITY_EDITOR_PATH (
  set "UNITY_EXE=%UNITY_EDITOR_PATH%"
) else (
  set "UNITY_EXE=%ProgramFiles%\Unity\Hub\Editor\6000.3.0f1\Editor\Unity.exe"
)
if not exist "%UNITY_EXE%" (
  echo Unity Editor was not found.
  echo Set UNITY_EDITOR_PATH to the full path of Unity.exe or install Unity 6000.3 LTS.
  exit /b 2
)
if not exist "%PROJECT_DIR%Build" mkdir "%PROJECT_DIR%Build"
"%UNITY_EXE%" -batchmode -quit -projectPath "%PROJECT_DIR%" -executeMethod AetherRiftEditor.AetherRiftBuildPipeline.BuildAndroidApkBatch -logFile "%PROJECT_DIR%Build\AndroidBuild.log"
set "BUILD_EXIT=%ERRORLEVEL%"
if not "%BUILD_EXIT%"=="0" (
  echo APK build failed. Review Build\AndroidBuild.log and Build\Android\BuildReport.txt.
  exit /b %BUILD_EXIT%
)
echo APK build command completed. Check Build\Android\AetherRift-MOBA.apk.
endlocal
