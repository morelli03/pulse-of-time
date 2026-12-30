@echo off
setlocal
chcp 65001 >nul
title Pulse of Time - Read-Only Diagnostics (doctor)

set "EXE=%~dp0PulseOfTime.exe"
if not exist "%EXE%" set "EXE=%~dp0publish\PulseOfTime.exe"
if not exist "%EXE%" (
    echo [ERROR] PulseOfTime.exe not found next to this script.
    pause
    exit /b 1
)

echo ============================================================================
echo  Pulse of Time - Read-Only Diagnostics (Triforce / Lichii / Fritchii)
echo  (Zero writes to the game, save files, or DualSense controller)
echo ============================================================================
echo.

echo [1/3] Full environment check (doctor)...
"%EXE%" doctor
set "RC=%ERRORLEVEL%"

echo.
echo [2/3] Guest memory layout summary (meminfo)...
"%EXE%" meminfo

echo.
echo [3/3] Live Link state snapshot for 2 seconds (state 2)...
"%EXE%" state 2

echo.
echo Diagnostics finished (doctor exit code: %RC%).
pause
exit /b %RC%
