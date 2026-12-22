@echo off
setlocal
cd /d "%~dp0"
if exist engine\scrcpy.exe if exist engine\adb.exe exit /b 0
if exist engine (
    echo The existing engine folder is incomplete. Move it aside and run setup again.
    exit /b 1
)
set "version=5.1"
set "archive=scrcpy-win64-v%version%"
set "hash=c605b06a5875f54dcceecc499dcee0eca0e3102ecfacf738660c12dbcbdc78d4"
if not exist .engine-download mkdir .engine-download
set "zip=.engine-download\%archive%.zip"
if not exist "%zip%" (
    curl.exe -fL --connect-timeout 12 --max-time 120 -o "%zip%" "https://github.com/Genymobile/scrcpy/releases/download/v%version%/%archive%.zip"
    if errorlevel 1 curl.exe -fL --connect-timeout 12 --max-time 120 -H Accept:application/octet-stream -o "%zip%" "https://api.github.com/repos/Genymobile/scrcpy/releases/assets/867802951"
)
certutil -hashfile "%zip%" SHA256 | findstr /i /x /c:"%hash%" >nul
if errorlevel 1 (
    echo Download failed or the checksum did not match.
    if exist "%zip%" del "%zip%"
    pause
    exit /b 1
)
tar.exe -xf "%zip%" -C .engine-download
if errorlevel 1 exit /b 1
if not exist ".engine-download\%archive%\scrcpy.exe" exit /b 1
if not exist ".engine-download\%archive%\adb.exe" exit /b 1
move ".engine-download\%archive%" engine >nul
if errorlevel 1 exit /b 1
del "%zip%"
rmdir .engine-download
echo scrcpy %version% is ready. Start Mirror.exe.
