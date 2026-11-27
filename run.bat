@echo off
setlocal
if not exist DigDug.exe (
    call build.bat
    if errorlevel 1 exit /b 1
)
start "" DigDug.exe
