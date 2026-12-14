# Менеджер проєктів — лабораторні роботи 1–6

Курс «Серверне Web-програмування», **варіант 4 — Менеджер проєктів**
(сутності: Співробітник ↔ Проєкт, зв'язок багато-до-багатьох).

| ЛР | Тема | Де в репозиторії | Опис |
|----|------|------------------|------|
| 1 | ASP.NET Core MVC, EF Core, CRUD | `src/ProjectManager.Web` | [docs/LR1.md](docs/LR1.md) |
| 2 | Сесії, валідація моделей | `src/ProjectManager.Web` | [docs/LR2.md](docs/LR2.md) |
| 3 | Identity: вхід, реєстрація, ролі, адмін-панель | `src/ProjectManager.Web` | [docs/LR3.md](docs/LR3.md) |
| 4 | SignalR: чат проєкту лише для його учасників | `src/ProjectManager.Web` | [docs/LR4.md](docs/LR4.md) |

## Вимоги

* .NET SDK 10 (Visual Studio 2026 або `dotnet` CLI).
* SQL Server не потрібен: використовується SQLite, і файл БД створюється автоматично в `App_Data`.

## Запуск

```powershell
dotnet run --project src/ProjectManager.Web --launch-profile http
```

Після запуску відкрийте http://localhost:5250. Під час першого запуску застосовуються міграції та
додаються демонстраційні дані.

Демонстраційні облікові записи (з `appsettings.json`):

* адміністратор (`SeedAdmin`): `admin@pm.local` / `Admin123!`;
* співробітники для перевірки чатів (`DemoUsers`): `olena.kovalenko@pm.local`, `andrii.shevchuk@pm.local`,
  `maria.bondarenko@pm.local`, `taras.lysenko@pm.local`, пароль `Demo123!`.
