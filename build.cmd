@echo off
setlocal
cd /d "%~dp0"
set "compiler=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" (
    echo The .NET Framework C# compiler is required.
    exit /b 1
)
if not exist dist mkdir dist
"%compiler%" /nologo /codepage:65001 /target:winexe /win32icon:Mirror.ico /out:dist\Mirror.exe Mirror.cs
if errorlevel 1 exit /b 1
copy /y setup-engine.cmd dist\setup-engine.cmd >nul
if errorlevel 1 exit /b 1
echo Built dist\Mirror.exe
