@echo off
REM ==============================================================================
REM DCFormaCalc Android APK Builder
REM ==============================================================================
REM Builds a Release APK and copies it to the project root for easy access.
REM Use this to get an APK file you can transfer to your phone via USB, email, etc.
REM ==============================================================================

setlocal enabledelayedexpansion

echo.
echo ==============================================================================
echo DCFormaCalc - Android APK Builder
echo ==============================================================================
echo.

REM Check if dotnet is available
where dotnet >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] dotnet not found in PATH. Install .NET 10 SDK.
    pause
    exit /b 1
)

REM Navigate to project root
cd /d "%~dp0"

echo [INFO] Building DCFormaCalc.Mobile for Android (Release)... 
echo.

REM Build with release signing using keystore
dotnet build src/DCFormaCalc.Mobile/DCFormaCalc.Mobile.csproj -f net10.0-android -c Release -p:AndroidPackageFormat=apk 

if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Build failed. Check output above.
    pause
    exit /b 1
)

echo.
echo [OK] Build successful.
echo.

REM Find the APK location
set APK_PATH=
for /r "src\DCFormaCalc.Mobile\bin\Release\net10.0-android" %%f in (*-Signed.apk) do (
    set APK_PATH=%%f
)

if "!APK_PATH!"=="" (
    echo [ERROR] APK not found in expected output directory.
    pause
    exit /b 1
)

echo [INFO] Found APK: !APK_PATH!
echo.

REM Copy to project root with friendly name
set OUTPUT_NAME=IzracunajMe-v0.1.0.apk
copy "!APK_PATH!" "!OUTPUT_NAME!" >nul

if %errorlevel% neq 0 (
    echo [ERROR] Failed to copy APK to project root.
    pause
    exit /b 1
)

echo.
echo ==============================================================================
echo SUCCESS! APK ready at:
echo   %CD%\!OUTPUT_NAME!
echo ==============================================================================
echo.
echo You can now:
echo   1. Transfer !OUTPUT_NAME! to your phone (USB, email, cloud, etc.)
echo   2. Open it on your phone to install
echo   3. Enable "Install unknown apps" for your file manager/browser if prompted
echo.
echo NOTE: For the app to work on a physical phone, you need either:
echo   a) Run 'adb reverse tcp:5200 tcp:5200' with phone connected via USB, OR
echo   b) Update appsettings.Development.json BaseUrl to your PC's LAN IP
echo      and rebuild (see ANDROID_DOWNLOAD_GUIDE.md)
echo.
pause

