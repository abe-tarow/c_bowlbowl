@echo off
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo [ERROR] .NET Framework C# compiler csc.exe not found.
    exit /b 1
)

echo Building DigDug.exe...
"%CSC%" /nologo /target:winexe /optimize+ /out:DigDug.exe /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll src\*.cs
if errorlevel 1 (
    echo [ERROR] Build failed.
    exit /b 1
)

echo Build succeeded: %CD%\DigDug.exe
exit /b 0
