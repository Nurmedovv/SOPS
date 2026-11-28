@echo off
chcp 65001 >nul
setlocal EnableExtensions
title Lab3 Launcher

rem ============================================================
rem  Lab3 - one-click launch of all SOA services
rem  5101 Registry | 5102 Payment | 5105 External
rem  5103 Shop     | 5106 Orders
rem  5104 Client1  | 5107 Client2
rem ============================================================

set "ROOT=%~dp0"

where dotnet >nul 2>&1
if errorlevel 1 (
    echo [ERROR] .NET SDK not found.
    echo Install from: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

echo.
echo ============================================
echo    Lab3 SOA - starting services
echo ============================================
echo.

rem --- Phase 1: infrastructure ---
call :Launch "Lab3 Registry :5101"  ServiceRegistry  5101
call :Launch "Lab3 Payment  :5102"  PaymentService   5102
call :Launch "Lab3 External :5105"  ExternalApi      5105

echo       waiting for registry...
call :WaitHttp http://localhost:5101/api/services 45
if errorlevel 1 echo       [WARN] registry still not ready

rem --- Phase 2: application services ---
echo.
echo [2/4] application services (self-register into registry)
call :Launch "Lab3 Shop     :5103"  ShopService      5103
call :Launch "Lab3 Orders   :5106"  OrdersService    5106
timeout /t 6 /nobreak >nul

rem --- Phase 3: web clients ---
echo.
echo [3/4] web clients
call :Launch "Lab3 Client1  :5104"  WebClient        5104
call :Launch "Lab3 Client2  :5107"  OrdersClient     5107

rem --- Phase 4: wait + browser ---
echo.
echo [4/4] waiting for clients...
call :WaitHttp http://localhost:5104 60
call :WaitHttp http://localhost:5107 60

echo.
echo ============================================
call :Probe http://localhost:5101 && echo   Registry     :5101  OK
call :Probe http://localhost:5102 && echo   Payment      :5102  OK
call :Probe http://localhost:5103 && echo   ShopService  :5103  OK
call :Probe http://localhost:5105 && echo   ExternalApi  :5105  OK
call :Probe http://localhost:5106 && echo   OrdersService:5106  OK
call :Probe http://localhost:5104 && echo   WebClient    :5104  OK
call :Probe http://localhost:5107 && echo   OrdersClient :5107  OK
echo ============================================
echo.

call :Probe http://localhost:5104
if errorlevel 1 (
    echo   WebClient not ready - look into service windows.
    echo   Then open manually: http://localhost:5104
) else (
    echo   Opening browser: http://localhost:5104
    echo   Second client:   http://localhost:5107
    start "" "http://localhost:5104"
)

echo.
echo   Close service windows to stop, or run stop-all.bat
echo.
timeout /t 4 >nul
exit /b 0

rem ============================================================
rem  Launch "window title" ProjectName Port
rem ============================================================
:Launch
set "TITLE=%~1"
set "PROJ=%~2"
set "PORT=%~3"
echo   %PROJ% :%PORT%
rem double-double quotes let paths with spaces survive cmd /k
start "%TITLE%" cmd /k "cd /d ""%ROOT%%PROJ%"" && dotnet run --urls http://localhost:%PORT%"
exit /b 0

rem ============================================================
rem  WaitHttp URL SECONDS
rem ============================================================
:WaitHttp
set "URL=%~1"
set /a "MAX=%~2"
set /a "W=0"
:WLoop
powershell -NoProfile -Command "try { Invoke-WebRequest -Uri '%URL%' -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }" >nul 2>&1
if not errorlevel 1 exit /b 0
timeout /t 1 /nobreak >nul
set /a "W+=1"
if %W% LSS %MAX% goto WLoop
exit /b 1

rem ============================================================
rem  Probe URL
rem ============================================================
:Probe
powershell -NoProfile -Command "try { Invoke-WebRequest -Uri '%~1' -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }" >nul 2>&1
exit /b %errorlevel%
