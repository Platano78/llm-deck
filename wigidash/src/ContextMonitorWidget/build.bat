@echo off
REM Build Context Monitor Widget against .NET Framework 4.7.2. You need, on Windows:
REM   1. Visual Studio 2022+ OR Build Tools (any edition) with MSBuild
REM      https://visualstudio.microsoft.com/downloads/  (".NET desktop development" workload)
REM   2. .NET Framework 4.7.2 Developer Pack (the classic targeting pack)
REM      https://dotnet.microsoft.com/download/dotnet-framework/net472
REM   3. WigiDashWidgetFramework.dll in this folder (see the repo README)
REM   - Newtonsoft.Json.dll in this folder too (NuGet: Newtonsoft.Json, 13.x for net472)
REM The modern `dotnet` CLI / .NET SDK CANNOT build this project - it needs full MSBuild.

setlocal

REM 1. Verify the .NET Framework 4.7.2 targeting pack is installed (machine-wide, any-VS).
set "REFASM=%ProgramFiles(x86)%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.7.2"
if not exist "%REFASM%" goto :no_pack

REM 2. Locate any MSBuild-capable VS / Build Tools install (edition-agnostic).
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" set "VSWHERE=%ProgramFiles%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" goto :no_vs
set "VSINSTALL="
for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -prerelease -products * -requires Microsoft.Component.MSBuild -property installationPath`) do set "VSINSTALL=%%i"
if not defined VSINSTALL goto :no_vs

echo Building Context Monitor Widget using "%VSINSTALL%"...
call "%VSINSTALL%\Common7\Tools\VsDevCmd.bat"
msbuild ContextMonitorWidget.csproj /t:Build /p:Configuration=Release /v:minimal
echo.
echo Build completed with exit code: %ERRORLEVEL%
goto :end

:no_pack
echo [ERROR] .NET Framework 4.7.2 targeting pack not found at:
echo         %REFASM%
echo         Install the ".NET desktop development" workload in Visual Studio, or the
echo         .NET Framework 4.7.2 Developer Pack: https://dotnet.microsoft.com/download/dotnet-framework/net472
echo         The modern dotnet CLI / .NET SDK cannot build this; you need MSBuild + this pack.
exit /b 1

:no_vs
echo [ERROR] No MSBuild-capable Visual Studio / Build Tools install found.
echo         Install VS 2022+ or Build Tools from https://visualstudio.microsoft.com/downloads/
echo         with the ".NET desktop development" workload.
exit /b 1

:end
endlocal
