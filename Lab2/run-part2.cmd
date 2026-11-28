@echo off
rem Lab 2, part 2 (variant 1.2): gRPC service + application
setlocal
cd /d "%~dp0"

rem find the lab folder (name contains non-ASCII characters)
set "LAB2="
for /d %%D in ("2*") do set "LAB2=%%D"
if not defined LAB2 (
  echo Lab folder not found
  pause
  exit /b 1
)

rem stop leftovers from a previous run (ports must be free)
call "%~dp0stop.cmd"

echo Starting gRPC service (port 5202)...
start "gRPC-service 5202" cmd /k dotnet run --project "%LAB2%\GrpcService"

echo Starting application (port 5302)...
start "Lab2Grpc 5302" cmd /k dotnet run --project "%LAB2%\Lab2Grpc"

rem wait until both ports are listening (max 60 s)
set /a n=0
:wait
timeout /t 1 /nobreak >nul
set /a n+=1
powershell -NoProfile -Command "$a=[bool](Get-NetTCPConnection -LocalPort 5202 -State Listen -EA 0); $b=[bool](Get-NetTCPConnection -LocalPort 5302 -State Listen -EA 0); if($a -and $b){exit 0}else{exit 1}"
if not errorlevel 1 goto ready
if %n% lss 60 goto wait
echo Ports 5202/5302 are not up yet - check the service windows.
pause
exit /b 1

:ready
echo.
echo Part 2 is running:
echo   application : http://localhost:5302
echo   gRPC        : http://localhost:5202 (HTTP/2)
echo   contract    : Shared\protos\club_service.proto
echo.
start "" http://localhost:5302
exit /b 0
