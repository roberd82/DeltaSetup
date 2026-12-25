@echo off
setlocal
rem Turns the output of build-gui into the file that gets released, in artifacts\dist.
pushd "%~dp0.."

set "RID=%~1"
if "%RID%"=="" goto :usage
set "OUT=artifacts\%RID%"
set "DIST=artifacts\dist"
if not exist "%DIST%" mkdir "%DIST%"

if /i "%RID:~0,4%"=="win-" goto :windows
if /i "%RID:~0,6%"=="linux-" goto :linux
if /i "%RID:~0,4%"=="osx-" goto :macos
echo unknown rid: %RID%
goto :failed

:windows
copy /y "%OUT%\gui\DeltaSetup.Gui.exe" "%DIST%\DeltaSetup-%RID%.exe" >nul
if errorlevel 1 goto :failed
goto :done

:linux
if not exist "%OUT%\gui\DeltaSetup.Gui" goto :failed
rem Not Windows' own tar: it would leave the program without its executable bit.
dotnet run tools\PackTarball.cs -- "%OUT%\gui\DeltaSetup.Gui" DeltaSetup "%DIST%\DeltaSetup-%RID%.tar.gz"
if errorlevel 1 goto :failed
goto :done

:macos
echo macOS apps are packaged by tools/package.sh %RID%, on macOS or on Linux with rcodesign.
goto :failed

:done
popd
if not defined NOPAUSE if not defined CI pause
exit /b 0

:usage
echo usage: tools\package.bat ^<rid^>   e.g. win-x64
:failed
echo.
echo Packaging failed.
popd
if not defined NOPAUSE if not defined CI pause
exit /b 1
