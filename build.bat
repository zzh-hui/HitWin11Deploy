@echo off
chcp 65001 >nul
setlocal

set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.0 csc.exe not found.
    echo Please install .NET Framework 4.0 or later.
    pause
    exit /b 1
)

if not exist bin\Release mkdir bin\Release

"%CSC%" /nologo /target:winexe /optimize+ /out:bin\Release\HitWin11Deploy.exe ^
  /resource:assets\MAS_AIO.cmd,MAS_AIO.cmd ^
  /r:System.dll ^
  /r:System.Core.dll ^
  /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll ^
  /r:System.Xml.dll ^
  src\HitWin11Deploy\Program.cs ^
  src\HitWin11Deploy\Catalog.cs ^
  src\HitWin11Deploy\NativeMethods.cs ^
  src\HitWin11Deploy\Deployer.cs ^
  src\HitWin11Deploy\LanzouClient.cs ^
  src\HitWin11Deploy\MainForm.cs

if errorlevel 1 (
    echo [ERROR] Build failed.
    pause
    exit /b 1
)

echo.
echo [OK] Built: bin\Release\HitWin11Deploy.exe
echo.
echo NOTE: The exe is built against .NET Framework 4.0, works on Win7/8/10/11.
echo       For UAC-sensitive tasks (system settings, generated scripts),
echo       right-click the exe and "Run as administrator".
pause
