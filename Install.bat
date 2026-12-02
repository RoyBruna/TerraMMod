@echo off
title TerraMMod - Installer & Builder
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo ========================================================
    echo  .NET SDK no detectado / .NET SDK not found
    echo ========================================================
    echo  Instala .NET 8 SDK ejecutando en una terminal:
    echo    winget install Microsoft.DotNet.SDK.8
    echo  O descargalo desde: https://dotnet.microsoft.com/download
    echo ========================================================
    pause
    exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1" -Configuration Release -ManagedOnly
if errorlevel 1 (
    echo.
    echo Error al compilar / Build failed. Revisa el mensaje de arriba.
    pause
    exit /b 1
)

if exist "%~dp0dist\TerraMMod.exe" (
    start "" "%~dp0dist\TerraMMod.exe"
)
exit /b 0
