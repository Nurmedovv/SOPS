# Сквозная проверка ЛР3 (smoke test) — запускать при поднятых сервисах.
# Проверяет: реестр, оплату, 402 без токена, CRUD товаров и заказов, сторонний API.

$ErrorActionPreference = "Stop"
$base = @{
    Registry  = "http://localhost:5101"
    Payment   = "http://localhost:5102"
    Shop      = "http://localhost:5103"
    External  = "http://localhost:5105"
    Orders    = "http://localhost:5106"
}
$pass = 0; $fail = 0

function Assert-True($cond, $name) {
    if ($cond) { Write-Host "  [OK]   $name" -ForegroundColor Green; $script:pass++ }
    else       { Write-Host "  [FAIL] $name" -ForegroundColor Red;   $script:fail++ }
}

function Get-Json($url, $headers = $null) {
    (Invoke-WebRequest -Uri $url -Headers $headers -UseBasicParsing).Content | ConvertFrom-Json
}

function Invoke-JsonPost($url, $obj) {
    $json = $obj | ConvertTo-Json
    $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
    Invoke-WebRequest -Uri $url -Method Post -Body $bytes -ContentType "application/json; charset=utf-8" -UseBasicParsing
}

Write-Host "`n=== 1. Реестр ===" -ForegroundColor Cyan
try {
    $services = Get-Json "$($base.Registry)/api/services"
    $names = $services | ForEach-Object { $_.name }
    Assert-True ($names -contains "ShopService")   "ShopService зарегистрирован"
    Assert-True ($names -contains "OrdersService") "OrdersService зарегистрирован"
    $shopMethods = ($services | Where-Object name -eq "ShopService").methods | ForEach-Object name
    Assert-True ($shopMethods -contains "catalog.view")  "catalog.view в реестре"
    Assert-True ($shopMethods -contains "catalog.edit") "catalog.edit в реестре"
} catch { Assert-True $false "Реестр недоступен: $($_.Exception.Message)" }

Write-Host "`n=== 2. Доступ без токена (должен быть 402) ===" -ForegroundColor Cyan
try {
    Invoke-WebRequest -Uri "$($base.Shop)/api/products" -UseBasicParsing | Out-Null
    Assert-True $false "ShopService пропустил запрос без токена"
} catch {
    Assert-True ($_.Exception.Response.StatusCode.value__ -eq 402) "Shop: 402 без токена"
}
try {
    Invoke-WebRequest -Uri "$($base.Orders)/api/orders" -UseBasicParsing | Out-Null
    Assert-True $false "OrdersService пропустил запрос без токена"
} catch {
    Assert-True ($_.Exception.Response.StatusCode.value__ -eq 402) "Orders: 402 без токена"
}

Write-Host "`n=== 3. Оплата catalog.view ===" -ForegroundColor Cyan
$from = (Get-Date).ToUniversalTime().AddMinutes(-5).ToString("yyyy-MM-ddTHH:mm:ssZ")
$to   = (Get-Date).ToUniversalTime().AddDays(1).ToString("yyyy-MM-ddTHH:mm:ssZ")
$body = @{ organization="ООО «Компьютерный мир»"; serviceName="ShopService"; methodName="catalog.view"; paidFrom=$from; paidTo=$to }
try {
    $pay = Invoke-JsonPost "$($base.Payment)/api/payments" $body
    $token = ($pay.Content | ConvertFrom-Json).token
    Assert-True (-not [string]::IsNullOrEmpty($token)) "Выдан токен: $token"
} catch {
    $errBody = ""
    if ($_.Exception.Response) {
        $stream = $_.Exception.Response.GetResponseStream()
        if ($stream) {
            $stream.Position = 0
            $reader = New-Object System.IO.StreamReader($stream)
            $errBody = $reader.ReadToEnd()
        }
    }
    Assert-True $false "Оплата не прошла: $($_.Exception.Message) | body=$errBody"
    $token = $null
}

Write-Host "`n=== 4. Товары с токеном ===" -ForegroundColor Cyan
if ($token) {
    $products = Get-Json "$($base.Shop)/api/products?token=$token"
    Assert-True ($products.Count -ge 1) "Товары получены ($($products.Count))"

    $wbody = @{ organization="ООО «Компьютерный мир»"; serviceName="ShopService"; methodName="catalog.edit"; paidFrom=$from; paidTo=$to }
    $wpay = Invoke-JsonPost "$($base.Payment)/api/payments" $wbody
    $wtoken = ($wpay.Content | ConvertFrom-Json).token

    $create = @{ name="Smoke-товар"; category="Тест"; price=100; quantity=1 }
    $created = Invoke-JsonPost "$($base.Shop)/api/products?token=$wtoken" $create
    $newId = ($created.Content | ConvertFrom-Json).id
    Assert-True ($newId -gt 0) "Создан товар id=$newId"

    $upd = @{ name="Smoke-товар 2"; category="Тест"; price=200; quantity=2 }
    $u = Invoke-WebRequest -Uri "$($base.Shop)/api/products/$newId`?token=$wtoken" -Method Put -Body ([System.Text.Encoding]::UTF8.GetBytes(($upd | ConvertTo-Json))) -ContentType "application/json; charset=utf-8" -UseBasicParsing
    Assert-True ([int]$u.StatusCode -ge 200 -and [int]$u.StatusCode -lt 300) "Товар обновлён (HTTP $([int]$u.StatusCode))"

    $d = Invoke-WebRequest -Uri "$($base.Shop)/api/products/$newId`?token=$wtoken" -Method Delete -UseBasicParsing
    Assert-True ([int]$d.StatusCode -ge 200 -and [int]$d.StatusCode -lt 300) "Товар удалён (HTTP $([int]$d.StatusCode))"
}

Write-Host "`n=== 5. Заказы (OrdersService) ===" -ForegroundColor Cyan
$obody = @{ organization="ИП Иванов"; serviceName="OrdersService"; methodName="orders.view"; paidFrom=$from; paidTo=$to }
try {
    $opay = Invoke-JsonPost "$($base.Payment)/api/payments" $obody
    $otoken = ($opay.Content | ConvertFrom-Json).token
    $orders = Get-Json "$($base.Orders)/api/orders?token=$otoken"
    Assert-True ($orders.Count -ge 1) "Заказы получены ($($orders.Count))"
} catch {
    Assert-True $false "Orders: $($_.Exception.Message)"
}

Write-Host "`n=== 6. Сторонний API доставки ===" -ForegroundColor Cyan
try {
    $h = @{ "X-Api-Key" = "demo-shop-key" }
    $d = Get-Json "$($base.External)/api/delivery/estimate?city=Москва&weightKg=2" -headers $h
    Assert-True ($d.costRub -gt 0) "Стоимость доставки: $($d.costRub) ₽"
} catch {
    Assert-True $false "ExternalApi: $($_.Exception.Message)"
}
try {
    Invoke-WebRequest -Uri "$($base.External)/api/delivery/estimate?city=X&weightKg=1" -UseBasicParsing | Out-Null
    Assert-True $false "API без ключа должен отклонить"
} catch {
    Assert-True ($_.Exception.Response.StatusCode.value__ -eq 402) "External: 402 без ключа"
}

Write-Host ""
Write-Host "=== Итог: OK=$pass, FAIL=$fail ==="
if ($fail -eq 0) {
    Write-Host "SMOKE TEST PASSED" -ForegroundColor Green
} else {
    Write-Host "SMOKE TEST FAILED" -ForegroundColor Red
    exit 1
}

