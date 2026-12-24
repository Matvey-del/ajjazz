@echo off
setlocal
title AJAZZ CONTROL - Build
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERROR] .NET Framework 4.x C# compiler not found.
  echo Install .NET Framework 4.8 Developer Pack or use Visual Studio Build Tools.
  pause
  exit /b 1
)
if not exist "bin" mkdir "bin"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /out:bin\AJAZZ_CONTROL.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\Program.cs
if errorlevel 1 (
  echo.
  echo BUILD FAILED.
  pause
  exit /b 1
)
echo.
echo BUILD SUCCESS: bin\AJAZZ_CONTROL.exe
pause
