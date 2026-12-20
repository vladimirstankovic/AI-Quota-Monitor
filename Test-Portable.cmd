@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -Command "& ([scriptblock]::Create((Get-Content -LiteralPath '.\build.ps1' -Raw))) -Run"
if errorlevel 1 pause
