@echo off
setlocal
rem Publishes the installer for one runtime, with the patcher for it embedded.
pushd "%~dp0.."

set "RID=%~1"
if "%RID%"=="" goto :usage
if not exist tools\PackPatcher.cs goto :failed

set "OUT=artifacts\%RID%"
set "EXE=DeltaPatcherCLI"
if /i "%RID:~0,4%"=="win-" set "EXE=DeltaPatcherCLI.exe"

rem A single file everywhere. macOS keeps its native libraries next to it, signed inside the .app.
set "SINGLE=-p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true"
if /i "%RID:~0,4%"=="osx-" set "SINGLE=-p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true"

if exist "%OUT%" rmdir /s /q "%OUT%"
mkdir "%OUT%"

rem 1. The patcher for this platform
dotnet publish DeltaPatcherCLI\DeltaPatcher\DeltaPatcherCLI.csproj -c Release -r %RID% -m:1 -o "%OUT%\patcher"
if errorlevel 1 goto :failed

rem 2. Compress it
dotnet run tools\PackPatcher.cs -- "%OUT%\patcher\%EXE%" "%OUT%\patcher.br"
if errorlevel 1 goto :failed

rem 3. The GUI, with the patcher embedded
dotnet publish DeltaSetup.Gui\DeltaSetup.Gui.csproj -c Release -r %RID% --self-contained -p:PatcherPackage="%CD%\%OUT%\patcher.br" -p:PublishTrimmed=true -p:DebuggerSupport=false -p:EventSourceSupport=false -p:MetadataUpdaterSupport=false %SINGLE% -o "%OUT%\gui"
if errorlevel 1 goto :failed

popd
if not defined NOPAUSE if not defined CI pause
exit /b 0

:usage
echo usage: tools\build-gui.bat ^<rid^>   e.g. win-x64
:failed
echo.
echo Build failed.
popd
if not defined NOPAUSE if not defined CI pause
exit /b 1
