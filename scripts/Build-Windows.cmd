@echo off
setlocal
pushd "%~dp0.." || exit /b 1
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if /i "%VSCMD_ARG_TGT_ARCH%"=="x64" goto :compiler
if not exist "%VSWHERE%" goto :missing
set "VSROOT="
for /f "usebackq delims=" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%i"
if not defined VSROOT goto :missing
call "%VSROOT%\Common7\Tools\VsDevCmd.bat" -no_logo -arch=x64 -host_arch=x64
if errorlevel 1 goto :failed
:compiler
if not exist build\app\ds3lock\bin\win64 mkdir build\app\ds3lock\bin\win64
if not exist build\app\ds3lock\resources\settings mkdir build\app\ds3lock\resources\settings
copy /y driver\ds3lock\driver.vrdrivermanifest build\app\ds3lock\ >nul || goto :failed
copy /y driver\ds3lock\resources\settings\default.vrsettings build\app\ds3lock\resources\settings\ >nul || goto :failed
copy /y LICENSE build\app\LICENSE.txt >nul || goto :failed
copy /y third_party\openvr\LICENSE build\app\LICENSE-Valve.txt >nul || goto :failed
copy /y docs\QUICKSTART.txt build\app\QUICKSTART.txt >nul || goto :failed
cl.exe /nologo /std:c++17 /EHsc /O2 /MT /utf-8 /Ithird_party\openvr /LD src\driver\driver.cpp /Fobuild\driver.obj /link /OUT:build\app\ds3lock\bin\win64\driver_ds3lock.dll /IMPLIB:build\driver.lib /INCREMENTAL:NO
if errorlevel 1 goto :failed
dumpbin.exe /exports build\app\ds3lock\bin\win64\driver_ds3lock.dll | findstr /C:"HmdDriverFactory" >nul
if errorlevel 1 goto :failed
cl.exe /nologo /std:c++17 /EHsc /O2 /MT /utf-8 /Ithird_party\openvr /Isrc\driver tests\filter.cpp /Fobuild\filter.obj /Febuild\filter.exe
if errorlevel 1 goto :failed
build\filter.exe || goto :failed
call scripts\Build-Panel.cmd build\app
if errorlevel 1 goto :failed
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /optimize+ /codepage:65001 /r:System.Core.dll /out:build\PanelTests.exe src\panel\Link.cs tests\PanelTests.cs
if errorlevel 1 goto :failed
build\PanelTests.exe || goto :failed
echo Build complete. The portable application is in build\app.
popd
exit /b 0
:missing
echo Install Visual Studio Build Tools with Desktop development with C++ and the Windows SDK.
:failed
popd
exit /b 1
