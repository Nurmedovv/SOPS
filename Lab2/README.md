# Лабораторная работа №2 — WCF REST и gRPC

Одна предметная область (**клубы и игроки**, вариант из лабы 1) двумя технологиями сервисов:  
**часть 1 (вариант 1.1)** — WCF-служба по REST (JSON) + MVC-приложение-клиент;  
**часть 2 (вариант 1.2)** — gRPC-служба (HTTP/2, protobuf) + MVC-приложение-клиент.

---

## 📋 Условие

Реализовать сервис и клиентское приложение, которые:

1. Возвращают **список клубов**.
2. Возвращают **таблицу игроков** выбранного клуба (колонки + строки).
3. Позволяют **обновить** запись игрока и сообщают **исходный клуб** (чтобы вернуть пользователя на его страницу).

**Часть 1** — контракт WCF (`[ServiceContract]`), публикация по `webHttpBinding` (REST, JSON), WSDL.  
**Часть 2** — контракт в `.proto`, генерация кода, обмен через gRPC (HTTP/2).

---

## 🛠 Стек технологий

<p align="left">
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET" height="28"/>
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" height="28"/>
  <img src="https://img.shields.io/badge/WCF-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="WCF" height="28"/>
  <img src="https://img.shields.io/badge/gRPC-4EAADC?style=for-the-badge&logo=grpc&logoColor=white" alt="gRPC" height="28"/>
  <img src="https://img.shields.io/badge/Protocol%20Buffers-4285F4?style=for-the-badge&logo=protobuf&logoColor=white" alt="Protobuf" height="28"/>
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" height="28"/>
  <img src="https://img.shields.io/badge/MS%20Access-A4373A?style=for-the-badge&logo=microsoftaccess&logoColor=white" alt="MS Access" height="28"/>
</p>

---

## 📚 Состав и порты

| Проект | Порт | Роль |
|--------|------|------|
| **WcfService** | 5201 | WCF REST: `GET /clubs`, `GET /clubs/{id}/players`, `POST /players/update` |
| **Lab2Wcf** | 5301 | MVC-клиент (часть 1), прокси `WcfClubProxy` |
| **GrpcService** | 5202 | gRPC (HTTP/2): `GetClubs`, `GetPlayers`, `UpdatePlayer` |
| **Lab2Grpc** | 5302 | MVC-клиент (часть 2) |
| **Shared** | — | DTO (`Dtos.cs`) + контракт `protos/club_service.proto` |
| **App_Data** | — | База Access `CRITTERS.accdb` |

### REST-контракт (WCF)

| Метод | URI | Ответ |
|-------|-----|-------|
| GET | `/clubs` | JSON-список клубов |
| GET | `/clubs/{clubId}/players` | таблица: columns + rows |
| POST | `/players/update` | `{ originalClubId }` |

### gRPC-контракт (`club_service.proto`)

```protobuf
service ClubService {
  rpc GetClubs (Empty) returns (ClubList);
  rpc GetPlayers (ClubRequest) returns (TableData);
  rpc UpdatePlayer (PlayerUpdate) returns (UpdateResult);
}
```

---

## 📁 Структура

```
Lab2/
├── README.md
├── run-part1.cmd                 -- WCF 5201 + Lab2Wcf 5301
├── run-part2.cmd                 -- gRPC 5202 + Lab2Grpc 5302
├── stop.cmd                      -- остановить остатки прошлого запуска
├── .vscode/                      -- launch/tasks
└── 2 Лаба/
    ├── App_Data/CRITTERS.accdb
    ├── Shared/
    │   ├── Dtos.cs, FileLog.cs, PlayerId.cs
    │   └── protos/club_service.proto
    ├── WcfService/               -- служба WCF (REST)
    ├── Lab2Wcf/                  -- клиент MVC (WCF)
    ├── GrpcService/              -- служба gRPC
    ├── Lab2Grpc/                 -- клиент MVC (gRPC)
    └── logs/                     -- логи служб
```

---

## 🚀 Запуск

**Требования:** .NET 10 SDK, Windows, база Access в `2 Лаба/App_Data/`.

### Часть 1 — WCF

```powershell
.\run-part1.cmd
```

- приложение: **http://localhost:5301**
- WCF REST: **http://localhost:5201/clubs**
- WSDL: **http://localhost:5201/?wsdl**

### Часть 2 — gRPC

```powershell
.\run-part2.cmd
```

- приложение: **http://localhost:5302**
- gRPC: **http://localhost:5202** (HTTP/2)
- контракт: `2 Лаба\Shared\protos\club_service.proto`

### Остановка

```powershell
.\stop.cmd
```

Скрипты сами освобождают порты и ждут, пока службы поднимутся (до 60 с).

---

## ✅ Что сделано

- [x] **Часть 1:** WCF-служба с `[ServiceContract]` / `WebGet` / `WebInvoke`, JSON, порт 5201
- [x] **Часть 1:** MVC-клиент `Lab2Wcf` + прокси, порт 5301
- [x] **Часть 2:** gRPC-служба на Kestrel HTTP/2, порт 5202
- [x] **Часть 2:** контракт `club_service.proto`, сообщения `ClubList` / `TableData` / `UpdateResult`
- [x] **Часть 2:** MVC-клиент `Lab2Grpc`, порт 5302
- [x] Общий слой `Shared` (DTO + proto) и логи в `logs/`
- [x] Скрипты `run-part1` / `run-part2` / `stop` с ожиданием портов

---

## 🔗 Полезное

- Контракт WCF: `2 Лаба/WcfService/IClubService.cs`
- Proto: `2 Лаба/Shared/protos/club_service.proto`
- Логи: `2 Лаба/logs/`

---

## 👤 Автор

**Нурмедов Азат**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com

---
---

# Laboratory Work #2 — WCF REST and gRPC

One domain (**clubs and players** from lab 1) implemented with two service technologies:  
**Part 1 (variant 1.1)** — WCF service over REST (JSON) + MVC client app;  
**Part 2 (variant 1.2)** — gRPC service (HTTP/2, protobuf) + MVC client app.

---

## 📋 Task

Implement a service and a client application that:

1. Return a **list of clubs**.
2. Return a **player table** for the selected club (columns + rows).
3. Allow **updating** a player record and return the **original club** (so the user can go back).

**Part 1** — WCF contract (`[ServiceContract]`), published with `webHttpBinding` (REST, JSON), WSDL.  
**Part 2** — contract in `.proto`, generated code, gRPC over HTTP/2.

---

## 🛠 Tech Stack

<p align="left">
  <img src="https://img.shields.io/badge/.NET%2010-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET" height="28"/>
  <img src="https://img.shields.io/badge/ASP.NET%20Core-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="ASP.NET Core" height="28"/>
  <img src="https://img.shields.io/badge/WCF-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="WCF" height="28"/>
  <img src="https://img.shields.io/badge/gRPC-4EAADC?style=for-the-badge&logo=grpc&logoColor=white" alt="gRPC" height="28"/>
  <img src="https://img.shields.io/badge/Protocol%20Buffers-4285F4?style=for-the-badge&logo=protobuf&logoColor=white" alt="Protobuf" height="28"/>
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#" height="28"/>
  <img src="https://img.shields.io/badge/MS%20Access-A4373A?style=for-the-badge&logo=microsoftaccess&logoColor=white" alt="MS Access" height="28"/>
</p>

---

## 🚀 Run

```powershell
.\run-part1.cmd    # WCF: app http://localhost:5301, REST http://localhost:5201/clubs
.\run-part2.cmd    # gRPC: app http://localhost:5302, service :5202 (HTTP/2)
.\stop.cmd         # stop leftovers
```

---

## ✅ Done

- [x] **Part 1:** WCF REST service (5201) + MVC client (5301)
- [x] **Part 2:** gRPC service on HTTP/2 (5202) + MVC client (5302)
- [x] Shared DTOs and `club_service.proto`
- [x] Run/stop scripts with port readiness checks

---

## 👤 Author

**Azat Nurmedov**  
Telegram: @fakevv | Instagram: nurmedovv | Email: azatnurmedovv2554@gmail.com
