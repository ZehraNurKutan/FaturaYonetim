@echo off
title Fatura / Siparis Yonetimi
cd /d "%~dp0"

set "DOTNET=C:\Program Files\dotnet\dotnet.exe"
if not exist "%DOTNET%" (
    echo .NET 8 bulunamadi.
    echo "C:\Program Files\dotnet\dotnet.exe" yolunu kontrol et.
    pause
    exit /b 1
)

echo Uygulama aciliyor, pencereyi kapatma...
"%DOTNET%" run --project "src\FaturaYonetim.App\FaturaYonetim.App.csproj"
echo.
echo Uygulama kapandi.
pause
