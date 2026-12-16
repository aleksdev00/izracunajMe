@echo off
REM =====================================================================
REM Build Android APK for PHYSICAL PHONE testing (LAN IP configuration)
REM =====================================================================
REM This script:
REM 1. Detects your LAN IP automatically
REM 2. Updates appsettings.json with that IP
REM 3. Builds a Debug APK
REM 4. Outputs APK location for phone transfer
REM =====================================================================

echo.
echo =====================================================================
echo Building DCFormaCalc APK for PHYSICAL PHONE
echo =====================================================================
echo.

REM Get LAN IP (first non-localhost IPv4)
for /f "tokens=2 delims=:" %%a in ('ipconfig ^| findstr /i "ipv4"') do (
    set LAN_IP=%%a
    goto :found_ip
)
:found_ip
if "%LAN_IP%"=="" (
    echo ERROR: Could not detect LAN IP. Are you connected to a network?
    echo Manually edit src/DCFormaCalc.Mobile/appsettings.json with your IP.
    pause
    exit /b 1
)

REM Trim spaces
for /f "tokens=*" %%a in ("%LAN_IP%") do set LAN_IP=%%a

echo Detected LAN IP: %LAN_IP%
echo.

REM Update appsettings.json
echo Updating appsettings.json with LAN IP...
echo { > src/DCFormaCalc.Mobile/appsettings.json
echo   "ApiSettings": { >> src/DCFormaCalc.Mobile/appsettings.json
echo     "BaseUrl": "http://%LAN_IP%:5200", >> src/DCFormaCalc.Mobile/appsettings.json
echo     "TimeoutSeconds": 15 >> src/DCFormaCalc.Mobile/appsettings.json
echo   } >> src/DCFormaCalc.Mobile/appsettings.json
echo } >> src/DCFormaCalc.Mobile/appsettings.json

echo Updated appsettings.json:
type src/DCFormaCalc.Mobile/appsettings.json
echo.

REM Build
echo Building Debug APK...
dotnet build src/DCFormaCalc.Mobile/DCFormaCalc.Mobile.csproj -f net10.0-android -c Debug -p:AndroidPackageFormat=apk --no-restore

if %errorlevel% neq 0 (
    echo.
    echo BUILD FAILED!
    pause
    exit /b 1
)

echo.
echo =====================================================================
echo BUILD SUCCESS!
echo =====================================================================
echo.

REM Find APK
for /r "src\DCFormaCalc.Mobile\bin" %%f in (*.apk) do (
    set APK_PATH=%%f
)

if defined APK_PATH (
    echo APK location: %APK_PATH%
    echo.
    echo NEXT STEPS:
    echo 1. Copy the APK to your phone (USB, email, cloud, etc.)
    echo 2. On phone: enable "Install unknown apps" for your file manager/browser
    echo 3. Install the APK
    echo 4. Make sure your API is running on PC: dotnet run --project src/DCFormaCalc.API
    echo 5. Phone and PC must be on SAME Wi-Fi network
) else (
    echo WARNING: APK not found in expected location
)

echo.
pause