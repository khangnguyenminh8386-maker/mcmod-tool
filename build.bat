@echo off
setlocal
cd /d "%~dp0"

set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Khong tim thay csc.exe cua .NET Framework 4.x.
  echo Hay cai .NET Framework 4.8 tren Windows.
  pause
  exit /b 1
)

set "REFS=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Net.Http.dll"

echo [1/2] Dang build MCModTool.exe ...
"%CSC%" /nologo /optimize+ /platform:x64 /codepage:65001 /target:winexe /out:MCModTool.exe %REFS% Program.cs MainForm.cs ModCore.cs MiniJson.cs Modrinth.cs ModrinthPicker.cs
if errorlevel 1 (
  echo Build that bai.
  pause
  exit /b 1
)

echo [2/2] Dang build ModCoreTests.exe ...
"%CSC%" /nologo /optimize+ /platform:x64 /codepage:65001 /target:exe /out:ModCoreTests.exe %REFS% Tests.cs ModCore.cs MiniJson.cs Modrinth.cs
if errorlevel 1 (
  echo Build test that bai.
  pause
  exit /b 1
)

echo.
echo Build thanh cong: MCModTool.exe
echo Chay ModCoreTests.exe de kiem tra.
pause
