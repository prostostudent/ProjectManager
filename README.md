# Менеджер проєктів — лабораторні роботи 1–6

Курс «Серверне Web-програмування», **варіант 4 — Менеджер проєктів**
(сутності: Співробітник ↔ Проєкт, зв'язок багато-до-багатьох).

| ЛР | Тема | Де в репозиторії | Опис |
|----|------|------------------|------|
| 1 | ASP.NET Core MVC, EF Core, CRUD | `src/ProjectManager.Web` | [docs/LR1.md](docs/LR1.md) |
| 2 | Сесії, валідація моделей | `src/ProjectManager.Web` | [docs/LR2.md](docs/LR2.md) |
| 3 | Identity: вхід, реєстрація, ролі, адмін-панель | `src/ProjectManager.Web` | [docs/LR3.md](docs/LR3.md) |
| 4 | SignalR: чат проєкту лише для його учасників | `src/ProjectManager.Web` | [docs/LR4.md](docs/LR4.md) |
| 5 | Web API, Repository, Swagger | `src/ProjectManager.Api` | [docs/LR5.md](docs/LR5.md) |
| 6 | Мікросервіси + API Gateway (YARP) | `microservices/` | [docs/LR6.md](docs/LR6.md) |

## Вимоги

* .NET SDK 10 (Visual Studio 2026 або `dotnet` CLI).
* SQL Server не потрібен: використовується SQLite, і файл БД створюється автоматично в `App_Data`.

## Запуск

MVC-застосунок (ЛР1–4), http://localhost:5250:

```powershell
dotnet run --project src/ProjectManager.Web --launch-profile http
```

Web API (ЛР5), Swagger UI на http://localhost:5280/swagger:

```powershell
dotnet run --project src/ProjectManager.Api --launch-profile http
```

Мікросервіси (ЛР6): три сервіси та шлюз в окремих вікнах, Swagger шлюзу на http://localhost:5100/swagger:

```powershell
powershell -ExecutionPolicy Bypass -File .\run-microservices.ps1
```

`-ExecutionPolicy Bypass` потрібен, бо Windows PowerShell за замовчуванням забороняє запуск скриптів;
дозвіл діє лише для цього запуску. Щоб зупинити все, закрийте вікна сервісів або виконайте
`Get-Process ProjectManager.* | Stop-Process -Force`.

Під час першого запуску застосовуються міграції та додаються демонстраційні дані.

Демонстраційні облікові записи (з `appsettings.json`):

* адміністратор (`SeedAdmin`): `admin@pm.local` / `Admin123!`;
* співробітники для перевірки чатів (`DemoUsers`): `olena.kovalenko@pm.local`, `andrii.shevchuk@pm.local`,
  `maria.bondarenko@pm.local`, `taras.lysenko@pm.local`, пароль `Demo123!`.

## Розгортання на Render

MVC-застосунок (ЛР1–4) розгортається як Docker-контейнер: `Dockerfile` у корені репозиторію.
Render не має окремого середовища .NET, тому в налаштуваннях вебсервісу треба обрати мову **Docker**.

1. Render → **New → Web Service** → репозиторій `prostostudent/ProjectManager`, гілка `main`.
2. **Language: Docker**. Root Directory — порожньо, Dockerfile Path — `./Dockerfile`.
3. Instance Type — **Free**.
4. **Environment Variables** — власні паролі замість демонстраційних, бо репозиторій публічний:
   `SeedAdmin__Password` і `DemoUsers__Password`. Вимоги до пароля: щонайменше 6 символів,
   велика й мала літери та цифра.
5. **Deploy Web Service**. Сайт буде доступний за адресою `https://<назва>.onrender.com`.

Файлова система на Render тимчасова. Після кожного розгортання, перезапуску чи «засинання»
безкоштовного сервісу (через 15 хв без запитів) БД SQLite створюється наново з демонстраційними даними.
Перший запит після «засинання» обробляється до хвилини.
