# Лабораторная работа №1 — ASP.NET Core MVC + MS Access

Web-приложение **«Клубы и игроки»** на ASP.NET Core MVC с доступом к базе **MS Access** через **OleDb**.  
**Вариант 6**: список клубов, игроки клуба, редактирование карточки игрока с возвратом в исходный клуб.

---

## 📋 Условие

Разработать web-приложение, которое:

1. Показывает **список клубов** из таблицы `Clubs`.
2. По клику на клуб показывает **игроков** из таблицы `Roster` (связь `Roster.ClubID → Clubs.ClubID`).
3. Позволяет **редактировать** поля игрока и сохранять изменения в БД.
4. После сохранения **возвращает** пользователя на страницу того клуба, из которого он пришёл.

Схему Access подготовить утилитой `DbSetup` (создание `Clubs`, колонки `ClubID`, тестовые данные, привязка игроков).

---

## 🛠 Стек технологий

<p align="left">
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET" height="28"/>
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" height="28"/>
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" height="28"/>
  <img src="https://img.shields.io/badge/MS%20Access-A4373A?style=for-the-badge&logo=microsoftaccess&logoColor=white" alt="MS Access" height="28"/>
  <img src="https://img.shields.io/badge/OleDb-6C757D?style=for-the-badge&logoColor=white" alt="OleDb" height="28"/>
  <img src="https://img.shields.io/badge/Razor-512BD4?style=for-the-badge&logoColor=white" alt="Razor" height="28"/>
</p>

---

## 📚 Состав

| Проект | Назначение |
|--------|------------|
| **Lab1Var6** | Основное MVC-приложение (Kestrel, Controllers + Views) |
| **DbSetup** | Консольная утилита: создание таблицы `Clubs`, колонки `ClubID` в `Roster`, тестовые клубы, привязка игроков |
| **App_Data/critters.accdb** | Файл базы Access |

### Контроллер `ClubsController`

| Действие | Метод | Что делает |
|----------|-------|------------|
| `Index` | GET | Список клубов (`ClubID`, `ClubName`) |
| `Players` | GET | Игроки выбранного клуба (`Roster WHERE ClubID = ?`) |
| `UpdatePlayer` | POST | `UPDATE Roster` по переданным полям → redirect на **исходный** клуб |

Маршрут по умолчанию: `{controller=Clubs}/{action=Index}/{id?}`.

---

## 📁 Структура

```
1 Лаба/
├── README.md
├── DbSetup/
│   ├── DbSetup.csproj
│   └── Program.cs                 -- миграция Access
└── Lab1Var6/
    ├── Lab1Var6.csproj            -- net10.0, System.Data.OleDb
    ├── Program.cs
    ├── appsettings.json
    ├── App_Data/
    │   └── critters.accdb
    ├── Controllers/
    │   └── ClubsController.cs
    ├── Models/
    │   └── ErrorViewModel.cs
    ├── Views/
    │   ├── Clubs/
    │   ├── Shared/
    │   ├── _ViewImports.cshtml
    │   └── _ViewStart.cshtml
    └── wwwroot/
```

---

## 🚀 Запуск

**Требования:** .NET 10 SDK, Microsoft Access Database Engine (OleDb), Windows (x64).

**1. Подготовить базу** (один раз) — из папки `1 Лаба`:

```powershell
dotnet run --project DbSetup
```

Утилита создаст таблицу `Clubs`, добавит `Roster.ClubID`, вставит 3 клуба и привяжет игроков.

**2. Запустить приложение:**

```powershell
dotnet run --project Lab1Var6
```

Откроется URL из консоли (см. `Properties/launchSettings.json`), обычно `http://localhost:5xxx` или `https://...`.

**3. Проверить:**

- главная — список клубов;
- клик по клубу — таблица игроков;
- редактирование игрока — сохранение и возврат в клуб.

---

## ✅ Что сделано

- [x] ASP.NET Core MVC (`net10.0`), маршрут на `ClubsController`
- [x] Подключение к Access через `System.Data.OleDb`
- [x] Список клубов и игроков выбранного клуба
- [x] Редактирование игрока (`UPDATE Roster`) с возвратом в исходный клуб
- [x] Утилита `DbSetup`: схема + тестовые данные + привязка `ClubID`
- [x] Статика, HTTPS redirect, Authorization pipeline

---

## 🔗 Полезное

- Схема БД: `App_Data/critters.accdb`
- Миграция: `DbSetup/Program.cs`
- Контроллер: `Lab1Var6/Controllers/ClubsController.cs`

---

## 👤 Автор

**Нурмедов Азат**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com

---
---

# Laboratory Work #1 — ASP.NET Core MVC + MS Access

A **“Clubs and Players”** web application on ASP.NET Core MVC with **MS Access** via **OleDb**.  
**Variant 6**: club list, club players, player card editing with return to the original club.

---

## 📋 Task

Develop a web application that:

1. Shows a **list of clubs** from the `Clubs` table.
2. On club click shows **players** from `Roster` (`Roster.ClubID → Clubs.ClubID`).
3. Allows **editing** player fields and saving changes to the DB.
4. After save **returns** the user to the club page they came from.

Prepare the Access schema with the `DbSetup` utility (create `Clubs`, `ClubID` column, seed data, link players).

---

## 🛠 Tech Stack

<p align="left">
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET" height="28"/>
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" height="28"/>
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" height="28"/>
  <img src="https://img.shields.io/badge/MS%20Access-A4373A?style=for-the-badge&logo=microsoftaccess&logoColor=white" alt="MS Access" height="28"/>
  <img src="https://img.shields.io/badge/OleDb-6C757D?style=for-the-badge&logoColor=white" alt="OleDb" height="28"/>
  <img src="https://img.shields.io/badge/Razor-512BD4?style=for-the-badge&logoColor=white" alt="Razor" height="28"/>
</p>

---

## 🚀 Run

**Requirements:** .NET 10 SDK, Microsoft Access Database Engine (OleDb), Windows (x64).

```powershell
# 1. Prepare the database (once)
dotnet run --project DbSetup

# 2. Run the app
dotnet run --project Lab1Var6
```

Open the URL printed in the console, check: club list → players → edit player → return to the original club.

---

## ✅ Done

- [x] ASP.NET Core MVC (`net10.0`) with `ClubsController`
- [x] Access via `System.Data.OleDb`
- [x] Club list and players of the selected club
- [x] Player editing (`UPDATE Roster`) with return to the original club
- [x] `DbSetup` utility: schema + seed data + `ClubID` links
- [x] Static files, HTTPS redirect, authorization pipeline

---

## 👤 Author

**Azat Nurmedov**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com
