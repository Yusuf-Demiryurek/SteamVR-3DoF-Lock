@echo off
setlocal
pushd "%~dp0" || exit /b 1
if not exist "ds3lock\bin\win64\driver_ds3lock.dll" (
    echo Extract the entire Windows ZIP before running Start.cmd.
    goto :failed
)
if not exist "SteamVR-3DoF-Lock.exe" goto :compile
if not exist "PoseCheck.exe" goto :compile
goto :launch
:compile
echo Preparing the English control panel locally with the Windows .NET Framework compiler...
call scripts\Build-Panel.cmd "."
if errorlevel 1 goto :failed
:launch
start "" "%CD%\SteamVR-3DoF-Lock.exe"
popd
exit /b 0
:failed
echo Could not start SteamVR 3DoF Lock. Review the error above.
pause
popd
exit /b 1
