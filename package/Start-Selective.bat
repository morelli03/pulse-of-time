@echo off
setlocal
chcp 65001 >nul
title Pulse of Time - Triforce 1.0 (Selective Mode)

set "EXE=%~dp0PulseOfTime.exe"
if not exist "%EXE%" set "EXE=%~dp0publish\PulseOfTime.exe"
if not exist "%EXE%" (
    echo [ERROR] PulseOfTime.exe not found next to this script.
    pause
    exit /b 1
)

echo ============================================================================
echo  Pulse of Time - SELECTIVE MODE (--selective)
echo  Triforce 1.0 / Lichii / Fritchii - OoT Switch 2 v1.1.1 (E0F3CCFA)
echo ============================================================================
echo  Physical-action haptics only:
echo    - 1:1 animation-synced footsteps (surface-aware: grass/stone/wood/sand),
echo      Iron Boots, puddles, jumps, landings, rolls, dodges
echo    - Button-agnostic sword slashes, 1-2-3 combos, charged spin attack,
echo      combat hits/parries/bosses, bow, slingshot, hookshot, items
echo    - NO background music bleed, NO sonar/radar/ambient/menu ticks
echo    - Relaxed L2/R2 at rest; active on shield, bow, lock-on, and actions
echo.
echo  Live tuning file (editable while playing):
echo    "%~dp0tuning-selective.json"
echo.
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

"%EXE%" --selective %*
set "RC=%ERRORLEVEL%"

echo.
echo Pulse of Time (Selective) exited with code %RC%.
pause
exit /b %RC%
