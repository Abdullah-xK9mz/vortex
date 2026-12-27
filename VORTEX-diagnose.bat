@echo off
setlocal
cd /d "%~dp0"
set "OUT=%~dp0vortex-diagnose.txt"

echo VORTEX diagnostics > "%OUT%"
echo date: %DATE% %TIME% >> "%OUT%"
echo folder: %CD% >> "%OUT%"
ver >> "%OUT%"
echo. >> "%OUT%"

echo --- files in this folder --- >> "%OUT%"
dir /b >> "%OUT%" 2>&1
echo. >> "%OUT%"

echo --- assets --- >> "%OUT%"
if exist "assets" (dir /b assets) >> "%OUT%" 2>&1
echo. >> "%OUT%"

echo --- .NET Framework release --- >> "%OUT%"
reg query "HKLM\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" /v Release >> "%OUT%" 2>&1
echo. >> "%OUT%"

echo --- WebView2 runtime --- >> "%OUT%"
reg query "HKLM\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}" /v pv >> "%OUT%" 2>&1
reg query "HKLM\SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}" /v pv >> "%OUT%" 2>&1
echo. >> "%OUT%"

echo --- running Vortex.exe --diag --- >> "%OUT%"
start "" /wait "Vortex.exe" --diag
echo exit code: %ERRORLEVEL% >> "%OUT%"
echo. >> "%OUT%"

echo --- vortex-log.txt --- >> "%OUT%"
if exist "vortex-log.txt" type "vortex-log.txt" >> "%OUT%"
if exist "%LOCALAPPDATA%\VORTEX\vortex-log.txt" type "%LOCALAPPDATA%\VORTEX\vortex-log.txt" >> "%OUT%"
echo. >> "%OUT%"
echo --- end --- >> "%OUT%"

echo.
echo Done.
echo Send this file: %OUT%
echo.
notepad "%OUT%"
pause
