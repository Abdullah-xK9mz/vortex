@echo off
setlocal
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find the .NET Framework compiler ^(csc.exe^).
  echo Install .NET Framework 4.8, then run this again.
  pause
  exit /b 1
)

echo Building VORTEX...
"%CSC%" /nologo /target:winexe /platform:x64 /langversion:5 /codepage:65001 /optimize+ /debug- ^
 /win32manifest:app.manifest ^
 /out:Vortex.exe ^
 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
 /r:System.Runtime.Serialization.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll ^
 /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll ^
 src\Log.cs src\Theme.cs src\Icons.cs src\AppSettings.cs src\Blocker.cs src\Store.cs src\Bridge.cs src\UrlUtil.cs ^
 src\FlatButton.cs src\TabStrip.cs src\BrowserTab.cs src\MainForm.cs src\Updater.cs src\AssemblyInfo.cs src\Program.cs

if errorlevel 1 (
  echo.
  echo BUILD FAILED - the message above names the file and the line.
  pause
  exit /b 1
)

echo.
echo BUILD OK - Vortex.exe is ready. Run start.bat
if /i not "%~1"=="nopause" pause
exit /b 0
