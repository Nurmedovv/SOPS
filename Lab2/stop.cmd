@echo off
rem Stop every lab 2 process (services and applications)
taskkill /f /im WcfService.exe /t >nul 2>&1
taskkill /f /im GrpcService.exe /t >nul 2>&1
taskkill /f /im Lab2Wcf.exe /t >nul 2>&1
taskkill /f /im Lab2Grpc.exe /t >nul 2>&1

powershell -NoProfile -Command "5201,5202,5301,5302 | ForEach-Object { Get-NetTCPConnection -LocalPort $_ -State Listen -ErrorAction SilentlyContinue | ForEach-Object { if ($_.OwningProcess -ne 4) { Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue } } }"

timeout /t 2 /nobreak >nul
echo All lab 2 processes stopped.
exit /b 0
