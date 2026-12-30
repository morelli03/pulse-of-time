@echo off
setlocal
chcp 65001 >nul
title Pulse of Time - Triforce 1.0 (Full Mode)

set "EXE=%~dp0PulseOfTime.exe"
if not exist "%EXE%" set "EXE=%~dp0publish\PulseOfTime.exe"
if not exist "%EXE%" (
    echo [ERROR] PulseOfTime.exe not found next to this script.
    pause
    exit /b 1
)

echo ============================================================================
echo  Pulse of Time - FULL MODE (Classic)
echo  Triforce 1.0 / Lichii / Fritchii - OoT Switch 2 v1.1.1 (E0F3CCFA)
echo ============================================================================
echo  Recommended Triforce settings (to avoid DualSense conflicts):
echo    - Options -^> Controls -^> Vibration            = Off
echo    - Options -^> Controls -^> DualSense HD Haptics = Off
echo    - DualSense connected via USB cable (Windows audio: Quadraphonic 4ch)
echo    - Disable Steam Input for PlayStation controllers if Steam is running
echo.
echo  Read-only on game memory: never modifies Triforce or save files.
echo  Press Ctrl+C or close this window to stop (controller resets cleanly).
echo ============================================================================
echo.

"%EXE%" %*
set "RC=%ERRORLEVEL%"

echo.
echo Pulse of Time exited with code %RC%.
pause
exit /b %RC%
