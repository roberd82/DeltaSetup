@echo off
setlocal enabledelayedexpansion
rem Publishes the patcher for each runtime given (default: win-x64).
pushd "%~dp0"

set "RIDS=%*"
if "%RIDS%"=="" set "RIDS=win-x64"

for %%R in (%RIDS%) do (
    set "RID=%%R"
    echo.
    echo === !RID! ===
    dotnet publish DeltaPatcherCLI.csproj -c Release -r !RID! --output "!RID:-=_!" -m:1
    if errorlevel 1 goto :failed
)

popd
if not defined NOPAUSE if not defined CI pause
exit /b 0

:failed
echo.
echo Build failed.
popd
if not defined NOPAUSE if not defined CI pause
exit /b 1