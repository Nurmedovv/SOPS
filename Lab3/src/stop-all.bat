@echo off
title Lab3 Stop
echo Stopping Lab3 services...
taskkill /F /IM ShopService.exe     >nul 2>&1
taskkill /F /IM OrdersService.exe   >nul 2>&1
taskkill /F /IM ServiceRegistry.exe >nul 2>&1
taskkill /F /IM PaymentService.exe  >nul 2>&1
taskkill /F /IM ExternalApi.exe     >nul 2>&1
taskkill /F /IM WebClient.exe       >nul 2>&1
taskkill /F /IM OrdersClient.exe    >nul 2>&1

rem also kill any leftover dotnet run host for these projects
for /f "tokens=2" %%P in ('tasklist /FI "IMAGENAME eq dotnet.exe" ^| findstr /I dotnet') do (
    powershell -NoProfile -Command "$p = Get-CimInstance Win32_Process -Filter \"ProcessId=%%P\"; if ($p.CommandLine -match 'Lab3|ShopService|OrdersService|ServiceRegistry|PaymentService|ExternalApi|WebClient|OrdersClient') { Stop-Process -Id %%P -Force }" >nul 2>&1
)

echo Done. You can close this window.
timeout /t 3 >nul
