# Лабораторная работа №3 — Распределённая система на парадигме СОА

Тема: **интернет-магазин компьютеров, периферии и комплектующих**.  
Распределённая система: реестр сервисов, сервис оплаты, прикладные сервисы, клиенты, сторонний платный API.

Полное описание проекта → **[PROJECT_DESCRIPTION.txt](PROJECT_DESCRIPTION.txt)**.

---

## 📋 Условие (кратко)

- Реестр (регистр) сервисов: БД из **3 таблиц** (сервисы → методы → аргументы).
- Сервис оплаты: оплата метода за период «с…по…» → **токен** клиенту и прикладному сервису.
- Прикладные сервисы **один раз** регистрируются в реестре; после оплаты проверяют токен и интервал.
- Не менее **двух** оплачиваемых методов у каждого прикладного сервиса + скрытые служебные методы.
- Клиенты: просмотр таблиц, добавление / редактирование / удаление записей (CRUD).
- Часть функциональности — через **сторонний платный WebAPI**.
- Оснастки для тестирования реестра и оплаты.

---

## 🛠 Стек технологий

<p align="left">
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET" height="28"/>
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" height="28"/>
  <img src="https://img.shields.io/badge/Minimal%20APIs-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="Minimal APIs" height="28"/>
  <img src="https://img.shields.io/badge/Razor%20Pages-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="Razor Pages" height="28"/>
  <img src="https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white" alt="SQLite" height="28"/>
  <img src="https://img.shields.io/badge/EF%20Core-68217A?style=for-the-badge&logo=dotnet&logoColor=white" alt="EF Core" height="28"/>
  <img src="https://img.shields.io/badge/xUnit-EE3F2D?style=for-the-badge&logo=xunit&logoColor=white" alt="xUnit" height="28"/>
  <img src="https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white" alt="Docker" height="28"/>
  <img src="https://img.shields.io/badge/Railway-8B5CF6?style=for-the-badge&logoColor=white" alt="Railway" height="28"/>
</p>

---

## 📚 Состав системы

| Сервис | Порт | Роль |
|--------|------|------|
| **ServiceRegistry** | 5101 | Реестр сервисов (3 таблицы: сервисы → методы → аргументы) |
| **PaymentService** | 5102 | Приём оплаты за метод на период → выдача токена |
| **ShopService** | 5103 | Прикладной сервис №1: товары (`catalog.view` / `catalog.edit`) |
| **OrdersService** | 5106 | Прикладной сервис №2: заказы (`orders.view` / `orders.edit`) |
| **WebClient** | 5104 | Веб-клиент №1: реестр, оплата, CRUD товаров |
| **OrdersClient** | 5107 | Веб-клиент №2: независимая оплата, CRUD заказов |
| **ExternalApi** | 5105 | Сторонний платный WebAPI (оценка доставки) |
| **Tools/RegistryTool** | — | Оснастка реестра (консоль) |
| **Tools/PaymentTool** | — | Оснастка оплаты (консоль) |
| **Lab3.Tests** | — | 22 автотеста xUnit |

### Ключевые файлы

| Файл | Сервис |
|------|--------|
| `src/ServiceRegistry/ServiceRegistryHost.cs` | Реестр сервисов |
| `src/PaymentService/PaymentServiceHost.cs` | Сервис оплаты |
| `src/ShopService/ShopServiceHost.cs` | Прикладной сервис «Товары» |
| `src/OrdersService/OrdersServiceHost.cs` | Прикладной сервис «Заказы» |
| `src/WebClient/WebClientHost.cs` + `Pages/` | Веб-клиент №1 |
| `src/OrdersClient/OrdersClientHost.cs` + `Pages/` | Веб-клиент №2 |
| `src/ExternalApi/ExternalApiHost.cs` | Сторонний платный API |
| `src/Tools/RegistryTool/RegistryToolHost.cs` | Оснастка реестра |
| `src/Tools/PaymentTool/PaymentToolHost.cs` | Оснастка оплаты |

---

## 📁 Структура

```
Lab3/
├── README.md
├── PROJECT_DESCRIPTION.txt
├── .gitignore
├── схема.png, ссылки.txt
└── src/
    ├── Lab3.slnx
    ├── docker-compose.yml
    ├── Dockerfile.client
    ├── start-all.ps1 / start-all.bat / stop-all.bat
    ├── e2e-test.ps1
    ├── ServiceRegistry/          -- реестр (5101)
    ├── PaymentService/           -- оплата (5102)
    ├── ShopService/              -- товары (5103)
    ├── OrdersService/            -- заказы (5106)
    ├── WebClient/                -- клиент №1 (5104)
    ├── OrdersClient/             -- клиент №2 (5107)
    ├── ExternalApi/              -- сторонний API (5105)
    ├── Tools/RegistryTool/
    ├── Tools/PaymentTool/
    └── Lab3.Tests/               -- 22 теста xUnit
```

---

## 🚀 Запуск

### Вариант A — Docker (рекомендуется, сервисы в сети)

```powershell
cd src
docker compose up --build
```

Сервисы общаются по именам Docker-сети: `service-registry`, `payment-service`,
`shop-service`, `orders-service`, `external-api` — **не localhost**.

Клиенты с хоста: **http://localhost:5104** и **http://localhost:5107**

Остановить: `docker compose down`

### Вариант B — локально (dotnet run, для отладки)

```powershell
cd src
powershell -ExecutionPolicy Bypass -File .\start-all.ps1     # или start-all.bat
powershell -ExecutionPolicy Bypass -File .\e2e-test.ps1      # smoke-тест
dotnet test Lab3.Tests\Lab3.Tests.csproj                     # автотесты
```

Клиенты: **http://localhost:5104** и **http://localhost:5107**

---

## 🔄 Как это работает

```
ShopService/OrdersService при старте → POST /api/services/register → ServiceRegistry
Клиент → POST /api/payments → PaymentService
PaymentService → проверка метода в Registry → токен клиенту
PaymentService → POST /api/payments/confirm (токен, интервал, метод) → прикладной сервис
Клиент → GET /api/products?token=... → прикладной сервис (проверка токена и времени)
```

Без токена или вне оплаченного интервала — **HTTP 402 Payment Required**.

---

## ✅ Что сделано

- [x] Реестр сервисов: 3 таблицы, регистрация прикладных сервисов, просмотр HTML+JSON
- [x] Сервис оплаты: проверка метода в реестре, токен, интервал «с…по…»
- [x] Два прикладных сервиса (товары, заказы) с двумя оплачиваемыми методами каждый
- [x] Два веб-клиента: независимая оплата + CRUD
- [x] Сторонний платный WebAPI (оценка доставки)
- [x] Оснастки: RegistryTool, PaymentTool
- [x] 22 автотеста xUnit — все проходят
- [x] Docker Compose + скрипты локального запуска + e2e smoke-тест

---

## 👤 Автор

**Нурмедов Азат**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com

---
---

# Laboratory Work #3 — Distributed System in the SOA Paradigm

Topic: **computer / peripherals / components online store**.  
Distributed system: service registry, payment service, application services, clients, third-party paid API.

Full project description → **[PROJECT_DESCRIPTION.txt](PROJECT_DESCRIPTION.txt)**.

---

## 📋 Task (short)

- Service registry DB: **3 tables** (services → methods → arguments).
- Payment service: pay for a method over a period → issue a **token** to client and application service.
- Application services **register once**; after payment they validate token and time window.
- At least **two** payable methods per application service + hidden utility methods.
- Clients: table view + create / update / delete (CRUD).
- Part of the functionality via a **third-party paid WebAPI**.
- Console tooling for registry and payment testing.

---

## 🛠 Tech Stack

<p align="left">
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET" height="28"/>
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" height="28"/>
  <img src="https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white" alt="SQLite" height="28"/>
  <img src="https://img.shields.io/badge/EF%20Core-68217A?style=for-the-badge&logo=dotnet&logoColor=white" alt="EF Core" height="28"/>
  <img src="https://img.shields.io/badge/xUnit-EE3F2D?style=for-the-badge&logo=xunit&logoColor=white" alt="xUnit" height="28"/>
  <img src="https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white" alt="Docker" height="28"/>
  <img src="https://img.shields.io/badge/Railway-8B5CF6?style=for-the-badge&logoColor=white" alt="Railway" height="28"/>
</p>

---

## 🚀 Run

```powershell
# Docker
cd src
docker compose up --build
# clients: http://localhost:5104 and http://localhost:5107

# or local
powershell -ExecutionPolicy Bypass -File .\start-all.ps1
powershell -ExecutionPolicy Bypass -File .\e2e-test.ps1
dotnet test Lab3.Tests\Lab3.Tests.csproj
```

---

## ✅ Done

- [x] Service registry (3 tables, HTML+JSON)
- [x] Payment service → token + time window
- [x] Two application services (products, orders), two payable methods each
- [x] Two web clients with independent payment and CRUD
- [x] Third-party paid WebAPI
- [x] Console tooling + 22 xUnit tests
- [x] Docker Compose, local scripts, e2e smoke test

---

## 👤 Author

**Azat Nurmedov**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com
