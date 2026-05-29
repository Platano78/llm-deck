@echo off
REM Deploy LLM Model Selector Widget to WigiDash Manager. Run AFTER build.bat (reads bin\Release).

setlocal
set "GUID=B2C3D4E5-F6A7-8901-2345-678901BCDEF0"
set "TARGET=%APPDATA%\G.SKILL\WigiDashManager\Widgets\%GUID%"
if not exist "%TARGET%" mkdir "%TARGET%"

REM Prefer the Release build; fall back to Debug.
set "DLL=bin\Release\%GUID%.dll"
if not exist "%DLL%" set "DLL=bin\Debug\%GUID%.dll"
if not exist "%DLL%" goto :nobuild
copy /Y "%DLL%" "%TARGET%\"

REM Optional assets / runtime deps (copied only if present).
if exist "icon.png" copy /Y "icon.png" "%TARGET%\"
if exist "Newtonsoft.Json.dll" copy /Y "Newtonsoft.Json.dll" "%TARGET%\"

echo.
echo Deployed %GUID% to:
echo   %TARGET%
echo Restart WigiDash Manager to load the widget.
echo If a copy failed with "access denied", fully exit WigiDash Manager
echo from the system tray (not just the window), then re-run this script.
goto :end

:nobuild
echo [ERROR] No built DLL found (bin\Release\%GUID%.dll). Run build.bat first.
exit /b 1

:end
endlocal
