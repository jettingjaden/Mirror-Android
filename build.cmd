@echo off
setlocal
cd /d "%~dp0"
set "compiler=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist dist mkdir dist
"%compiler%" /nologo /codepage:65001 /platform:x64 /target:winexe /win32icon:Mirror.ico /r:System.Web.Extensions.dll /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /out:dist\Mirror.exe MirrorWeb.cs || exit /b 1
"%compiler%" /nologo /codepage:65001 /target:exe /r:System.Web.Extensions.dll /out:dist\MirrorMcp.exe MirrorMcp.cs || exit /b 1
for %%F in (Microsoft.Web.WebView2.Core.dll Microsoft.Web.WebView2.WinForms.dll WebView2Loader.dll WebView2-LICENSE.txt setup-engine.cmd LICENSE) do (
    copy /y "%%F" dist\ >nul || exit /b 1
)
xcopy /i /e /y web dist\web >nul || exit /b 1
echo Built dist\Mirror.exe and dist\MirrorMcp.exe
