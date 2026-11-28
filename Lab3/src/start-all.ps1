# Запуск всех сервисов ЛР3 — открывает окна PowerShell для каждого сервиса.
# Порты:
#   5101 — ServiceRegistry
#   5102 — PaymentService
#   5103 — ShopService      (прикладной сервис №1: товары)
#   5104 — WebClient        (клиент №1)
#   5105 — ExternalApi      (сторонний платный API)
#   5106 — OrdersService    (прикладной сервис №2: заказы)
#   5107 — OrdersClient     (клиент №2)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

function Start-Service([string]$name, [string]$url) {
    Write-Host "Запуск $name ($url)..." -ForegroundColor Cyan
    Start-Process powershell -ArgumentList @(
        "-NoExit", "-Command",
        "Set-Location '$root\$name'; dotnet run --urls $url"
    ) -WindowStyle Minimized
}

Start-Service "ServiceRegistry" "http://localhost:5101"
Start-Service "PaymentService"  "http://localhost:5102"
Start-Service "ExternalApi"     "http://localhost:5105"
Start-Sleep -Seconds 4

Start-Service "ShopService"     "http://localhost:5103"
Start-Service "OrdersService"   "http://localhost:5106"
Start-Sleep -Seconds 5

Start-Service "WebClient"       "http://localhost:5104"
Start-Service "OrdersClient"    "http://localhost:5107"

Write-Host ""
Write-Host "Готово:" -ForegroundColor Green
Write-Host "  Клиент №1 (товары):  http://localhost:5104"
Write-Host "  Клиент №2 (заказы):  http://localhost:5107"
Write-Host "  Реестр (HTML):       http://localhost:5101"
Write-Host "  Оплаты (JSON):       http://localhost:5102/api/payments"
Write-Host ""
Write-Host "Порядок: Registry -> Payment/External -> Shop/Orders -> клиенты" -ForegroundColor Yellow
