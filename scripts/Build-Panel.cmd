@echo off
setlocal
pushd "%~dp0.." || exit /b 1
set "OUT=%~1"
if not defined OUT set "OUT=build\app"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Missing x64 .NET Framework compiler. Use the compiled Windows release.
    goto :failed
)
if not exist "%OUT%\" mkdir "%OUT%"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /out:"%OUT%\SteamVR-3DoF-Lock.exe" src\panel\*.cs
if errorlevel 1 goto :failed
"%CSC%" /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 /r:System.dll /r:System.Core.dll /out:"%OUT%\PoseCheck.exe" src\probe\PoseCheck.cs
if errorlevel 1 goto :failed
popd
exit /b 0
:failed
popd
exit /b 1
