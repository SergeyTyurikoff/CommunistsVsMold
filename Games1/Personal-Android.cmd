@echo off
setlocal
if not exist "%LOCALAPPDATA%\Iskria\Games1\Signing\personal.p12" (
    powershell.exe -NoProfile -File "%~dp0Personal-Android.ps1" -Setup
    if errorlevel 1 goto failed
)
powershell.exe -NoProfile -File "%~dp0Personal-Android.ps1"
if errorlevel 1 goto failed
pause
exit /b 0
:failed
echo No personal APK has been released. Check the message above.
pause
exit /b 1
