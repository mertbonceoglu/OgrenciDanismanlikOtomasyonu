@echo off
title Ogrenci Danismanlik Otomasyonu
echo ===================================================
echo   Ogrenci Danismanlik Otomasyonu Baslatiliyor...
echo ===================================================
echo.

REM MSSQL LocalDB servisini baslat
sqllocaldb start MSSQLLocalDB >nul 2>&1

echo Web Arayuzu        : http://localhost:5173/danismanlik
echo OBIS 1. Web Servis : http://localhost:5173/danismanlik/api/advisors/10001/students
echo OBIS 2. Web Servis : http://localhost:5173/danismanlik/api/departments/331100/advisors
echo.
echo (Sunucu hazir olunca tarayiciniz tek sekme olarak otomatik acilacaktir.)
echo (Kapatmak icin Ctrl+C yapabilir veya pencereyi kapatabilirsiniz.)
echo.

start "" /b powershell -NoProfile -WindowStyle Hidden -Command "for($i=0;$i -lt 180;$i++){ try { $null=Invoke-WebRequest 'http://localhost:5173/danismanlik/Account/Login' -UseBasicParsing -TimeoutSec 1; Start-Process 'http://localhost:5173/danismanlik'; break } catch { Start-Sleep -Milliseconds 500 } }"

dotnet run --project "%~dp0src\OgrenciDanismanlik.Web" --launch-profile http

pause
