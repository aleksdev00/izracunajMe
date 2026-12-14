@echo off
REM ==============================================================================
REM DCFormaCalc Android Emulator Launcher
REM ==============================================================================
REM This script builds the MAUI Android app, installs it on the running emulator,
REM and launches it. Prerequisites:
REM   - .NET 10 SDK with MAUI Android workload installed
REM   - Android emulator running (start from Android Studio or: emulator -avd <name>)
REM   - Android SDK in %LOCALAPPDATA%\Android\Sdk (default)
REM ==============================================================================

setlocal enabledelayedexpansion

echo.
echo ==============================================================================
echo DCFormaCalc - Android Emulator Launcher
echo ==============================================================================
echo.

REM Check if dotnet is available
where dotnet >nul 2>&1
if %errorlevel% neq 0 (
    echo [ERROR] dotnet not found in PATH. Install .NET 10 SDK.
    pause
    exit /b 1
)

REM Check for running emulator
echo [INFO] Checking for running Android emulator...
adb devices | findstr /R "emulator-[0-9]*[[:space:]]*device" >nul
if %errorlevel% neq 0 (
    echo [WARN] No running emulator detected.
    echo        Start an emulator from Android Studio first, or run:
    echo          emulator -avd <your_avd_name>
    echo.
    set /p CONTINUE="Continue anyway? (y/N): "
    if /i not "!CONTINUE!"=="y" (
        echo Aborted.
        pause
        exit /b 1
    )
) else (
    echo [OK] Emulator detected.
)

REM Navigate to project root
cd /d "%~dp0"

echo.
echo [INFO] Building DCFormaCalc.Mobile for Android (Release)... 
echo.

dotnet build src/DCFormaCalc.Mobile/DCFormaCalc.Mobile.csproj -f net10.0-android -c Release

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
for /r "src\DCFormaCalc.Mobile\bin\Release\net10.0-android" %%f in (*.apk) do (
    set APK_PATH=%%f
)

if "!APK_PATH!"=="" (
    echo [ERROR] APK not found in expected output directory.
    pause
    exit /b 1
)

echo [INFO] Found APK: !APK_PATH!
echo.

echo [INFO] Installing APK on emulator...
adb install -r "!APK_PATH!"

if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Install failed. Is the emulator running and authorized?
    pause
    exit /b 1
)

echo.
echo [OK] APK installed successfully.
echo.

REM Launch the app
echo [INFO] Launching DCFormaCalc on emulator...
adb shell monkey -p com.dcformacalc.mobile -c android.intent.category.LAUNCHER 1

if %errorlevel% neq 0 (
    echo [WARN] Launch command returned non-zero. App may still have started.
)

echo.
echo ==============================================================================
echo Done! DCFormaCalc should now be running on your Android emulator.
echo ==============================================================================
echo.
echo NOTE: The app connects to the API at http://10.0.2.2:5200
echo       Make sure the backend API is running (dotnet run --project src/DCFormaCalc.API)
echo.
pause