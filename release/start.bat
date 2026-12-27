@echo off
title VORTEX
cd /d "%~dp0"

if exist "Vortex.exe" goto run

echo Vortex.exe was not found. Building it from the source files...
call build.bat nopause
if not exist "Vortex.exe" (
  echo.
  echo Could not build Vortex.exe. Read the message above.
  pause
  exit /b 1
)

:run
start "" /d "%~dp0" "Vortex.exe"
exit /b 0
