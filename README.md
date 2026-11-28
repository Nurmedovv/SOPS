# СОПС — Сервис-ориентированные программные системы

Лабораторные работы по курсу **СОПС** (сервис-ориентированные программные системы).  
В репозитории — четыре лабораторные работы: от MVC с локальной БД до распределённой системы на парадигме СОА и автономной навигации робота в ROS 2.

**Вариант 6 / 1.1 / 1.2 / 3** (см. README каждой лабы).

---

## 📚 Лабораторные работы

| Лаба | Тема | Стек | Папка |
|------|------|------|-------|
| **№1** | Web-приложение: клубы и игроки (MVC + Access) | ASP.NET Core MVC, OleDb, MS Access | [`1 Лаба/`](1%20Лаба/) |
| **№2** | WCF REST + gRPC: та же предметная область двумя технологиями | .NET 10, WCF, gRPC, protobuf | [`Lab2/`](Lab2/) |
| **№3** | Распределённая система на парадигме **СОА** (интернет-магазин) | ASP.NET Core, minimal APIs, SQLite, Docker, xUnit | [`Lab3/`](Lab3/) |
| **№4** | Автономное движение робота: квадрат + обход препятствий | ROS 2 Foxy, Gazebo, RViz2, TurtleBot3, Python | [`Lab4/`](Lab4/) |

---

## 🚀 Быстрый старт

```bash
# Лаба 1 — MVC + Access
cd "1 Лаба"
dotnet run --project Lab1Var6          # http://localhost:5xxx (см. README)

# Лаба 2 — WCF (часть 1) или gRPC (часть 2)
cd Lab2
run-part1.cmd                          # WCF 5201 + приложение 5301
run-part2.cmd                          # gRPC 5202 + приложение 5302

# Лаба 3 — СОА (Docker или локально)
cd Lab3/src
docker compose up --build              # или start-all.ps1

# Лаба 4 — ROS 2 (Ubuntu 20.04 + Foxy)
cd Lab4/Вариант3
# см. README: colcon build + ros2 launch simple_nav ...
```

Подробности запуска — в **README** соответствующей лабы.

---

## 📁 Структура репозитория

```
СОПС/
├── README.md                    -- этот файл
├── График сдачи лабораторных работ.docx
├── 1 Лаба/
│   ├── README.md
│   ├── DbSetup/                 -- миграция/наливка Access
│   └── Lab1Var6/                -- ASP.NET Core MVC
├── Lab2/
│   ├── README.md
│   ├── run-part1.cmd / run-part2.cmd / stop.cmd
│   └── 2 Лаба/
│       ├── WcfService/ + Lab2Wcf/       -- REST (часть 1)
│       ├── GrpcService/ + Lab2Grpc/     -- gRPC (часть 2)
│       └── Shared/                      -- DTO + proto
├── Lab3/
│   ├── README.md, DEFENSE.md, DEPLOY.md
│   └── src/                     -- 7 сервисов + тесты + Docker
└── Lab4/
    ├── README.md
    └── Вариант3/
        ├── README.md
        └── simple_nav_ws/       -- пакет ROS 2 simple_nav
```

---

## 🛠 Стек (по лабам)

<p align="left">
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET" height="28"/>
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" height="28"/>
  <img src="https://img.shields.io/badge/WCF-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="WCF" height="28"/>
  <img src="https://img.shields.io/badge/gRPC-4EAADC?style=for-the-badge&logo=grpc&logoColor=white" alt="gRPC" height="28"/>
  <img src="https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white" alt="SQLite" height="28"/>
  <img src="https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white" alt="Docker" height="28"/>
  <img src="https://img.shields.io/badge/xUnit-EE3F2D?style=for-the-badge&logo=xunit&logoColor=white" alt="xUnit" height="28"/>
  <img src="https://img.shields.io/badge/ROS%202-22314E?style=for-the-badge&logo=ros&logoColor=white" alt="ROS 2" height="28"/>
  <img src="https://img.shields.io/badge/Gazebo-FF8C00?style=for-the-badge&logoColor=white" alt="Gazebo" height="28"/>
  <img src="https://img.shields.io/badge/Python-3776AB?style=for-the-badge&logo=python&logoColor=white" alt="Python" height="28"/>
</p>

---

## 👤 Автор

**Нурмедов Азат**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com

---

---

# SOPS — Service-Oriented Software Systems

Laboratory works for the **SOPS** (Service-Oriented Software Systems) course.  
The repository contains four labs: from an MVC app with a local DB, through WCF/gRPC, to a distributed SOA system and autonomous robot navigation in ROS 2.

---

## 📚 Laboratory Works

| Lab | Topic | Stack | Folder |
|-----|-------|-------|--------|
| **#1** | Web app: clubs and players (MVC + Access) | ASP.NET Core MVC, OleDb, MS Access | [`1 Лаба/`](1%20Лаба/) |
| **#2** | WCF REST + gRPC: same domain with two technologies | .NET 10, WCF, gRPC, protobuf | [`Lab2/`](Lab2/) |
| **#3** | Distributed system in the **SOA** paradigm (online store) | ASP.NET Core, minimal APIs, SQLite, Docker, xUnit | [`Lab3/`](Lab3/) |
| **#4** | Autonomous robot motion: square path + obstacle avoidance | ROS 2 Foxy, Gazebo, RViz2, TurtleBot3, Python | [`Lab4/`](Lab4/) |

---

## 🚀 Quick Start

```bash
# Lab 1 — MVC + Access
cd "1 Лаба"
dotnet run --project Lab1Var6

# Lab 2 — WCF (part 1) or gRPC (part 2)
cd Lab2
run-part1.cmd                          # WCF 5201 + app 5301
run-part2.cmd                          # gRPC 5202 + app 5302

# Lab 3 — SOA (Docker or local)
cd Lab3/src
docker compose up --build              # or start-all.ps1

# Lab 4 — ROS 2 (Ubuntu 20.04 + Foxy)
cd Lab4/Вариант3
# see README: colcon build + ros2 launch simple_nav ...
```

Details are in each lab’s **README**.

---

## 👤 Author

**Azat Nurmedov**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com
