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
start "" "Vortex.exe"

rem لو البرنامج قفل في أول 5 ثواني، بنوريك السجل بدل ما يقفل في السكات
timeout /t 5 /nobreak >nul
tasklist /fi "imagename eq Vortex.exe" | find /i "Vortex.exe" >nul
if errorlevel 1 (
  echo.
  echo ============================================================
  echo VORTEX closed immediately. This is the log:
  echo ============================================================
  echo.
  if exist "vortex-log.txt" type "vortex-log.txt"
  if exist "%LOCALAPPDATA%\VORTEX\vortex-log.txt" type "%LOCALAPPDATA%\VORTEX\vortex-log.txt"
  echo.
  echo ============================================================
  echo Run VORTEX-diagnose.bat and send the file it creates.
  echo ============================================================
  pause
)
exit /b 0
