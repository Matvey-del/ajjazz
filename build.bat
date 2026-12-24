@echo off
setlocal
title AJAZZ CONTROL STUDIO - Build
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
 echo [ERROR] .NET Framework C# compiler not found.
 echo Install .NET Framework 4.x Developer Pack / Build Tools.
 pause
 exit /b 1
)
if not exist "bin" mkdir "bin"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /out:bin\AJAZZ_CONTROL.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\Program.cs src\HidDiagnostics.cs
if errorlevel 1 (echo BUILD FAILED. See errors above.& pause & exit /b 1)
echo BUILD SUCCESS: bin\AJAZZ_CONTROL.exe
pause
