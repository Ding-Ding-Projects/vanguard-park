@echo off
rem Vanguard Park: build the release package (single portable .exe plus a .zip) into dist\.
setlocal
cd /d "%~dp0"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\build.ps1" -Package %*
exit /b %ERRORLEVEL%
