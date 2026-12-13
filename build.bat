@echo off
rem Vanguard Park: build from a fresh clone.
rem   build.bat           build the app into dist\
rem   build.bat --run     build, then start the app
rem The .NET 8 SDK is installed per user into .dotnet\ when no suitable SDK is found. No administrator rights needed.
setlocal
cd /d "%~dp0"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\build.ps1" %*
exit /b %ERRORLEVEL%
