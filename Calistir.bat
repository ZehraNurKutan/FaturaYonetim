@echo off
title Fatura / Siparis Yonetimi
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
    echo .NET 8 SDK bulunamadi.
    pause
    exit /b 1
)

echo Uygulama aciliyor, pencereyi kapatma...
dotnet run --project "src\FaturaYonetim.WinForms\FaturaYonetim.WinForms.csproj"
echo.
echo Uygulama kapandi.
pause
