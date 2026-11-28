@echo off
rem Lab 2, part 1 (variant 1.1): WCF REST service + application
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

echo Starting WCF service (port 5201)...
start "WCF-service 5201" cmd /k dotnet run --project "%LAB2%\WcfService"

echo Starting application (port 5301)...
start "Lab2Wcf 5301" cmd /k dotnet run --project "%LAB2%\Lab2Wcf"

rem wait until both ports are listening (max 60 s)
set /a n=0
:wait
timeout /t 1 /nobreak >nul
set /a n+=1
powershell -NoProfile -Command "$a=[bool](Get-NetTCPConnection -LocalPort 5201 -State Listen -EA 0); $b=[bool](Get-NetTCPConnection -LocalPort 5301 -State Listen -EA 0); if($a -and $b){exit 0}else{exit 1}"
if not errorlevel 1 goto ready
if %n% lss 60 goto wait
echo Ports 5201/5301 are not up yet - check the service windows.
pause
exit /b 1

:ready
echo.
echo Part 1 is running:
echo   application : http://localhost:5301
echo   WCF (REST)  : http://localhost:5201/clubs
echo   WSDL        : http://localhost:5201/?wsdl
echo.
start "" http://localhost:5301
exit /b 0
