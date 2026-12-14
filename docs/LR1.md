# ЛР1. Розробка web-додатку ASP.NET Core MVC

**Варіант 4 — Менеджер проєктів.** Сутності: *Співробітник* і *Проєкт*. Зв'язок «багато-до-багатьох»
реалізовано через проміжну сутність **ProjectAssignment** (призначення співробітника до проєкту) з
додатковими даними: роль у проєкті, дата призначення, відсоток зайнятості.

Проєкт: `src/ProjectManager.Web` (ASP.NET Core MVC, .NET 10, EF Core 10 + SQLite).

## 1. Схема даних

```mermaid
erDiagram
    Employees ||--o{ ProjectAssignments : "1 : N  (EmployeeId)"
    Projects  ||--o{ ProjectAssignments : "1 : N  (ProjectId)"

    Employees {
        int      Id PK
        string   FirstName "max 50"
        string   LastName "max 50"
        string   Email "max 100, UNIQUE"
        string   Phone "max 20, null"
        string   Position "max 80"
        string   Department "enum"
        datetime HireDate
        bool     IsActive
    }
    Projects {
        int      Id PK
        string   Name "max 100"
        string   Description "max 1000, null"
        datetime StartDate
        datetime EndDate "null"
        string   Status "enum"
        string   Priority "enum"
        real     Budget
    }
    ProjectAssignments {
        int      EmployeeId PK, FK
        int      ProjectId PK, FK
        string   Role "max 60"
        datetime AssignedDate
        int      AllocationPercent
    }
```

* `Employees (1) — (N) ProjectAssignments (N) — (1) Projects` ⇒ Employees **M : N** Projects.
* Первинний ключ `ProjectAssignments` складений — `(EmployeeId, ProjectId)`, тому одного співробітника не
  можна двічі призначити до того самого проєкту.
* Обидва зовнішні ключі мають `ON DELETE CASCADE`: під час видалення співробітника чи проєкту його
  призначення видаляються автоматично.

## 2. Що реалізовано

| Компонент | Файл |
|---|---|
| Моделі | `Models/Employee.cs`, `Models/Project.cs`, `Models/ProjectAssignment.cs`, `Models/Enums.cs` |
| Контекст БД (Fluent API, зв'язки, індекси) | `Data/AppDbContext.cs` |
| Міграція | `Data/Migrations/*_InitialCreate.cs` |
| Початкові дані | `Data/DbInitializer.cs` |
| Реєстрація контексту, міграція під час запуску | `Program.cs` |
| CRUD співробітників | `Controllers/EmployeesController.cs`, `Views/Employees/*` |
| CRUD проєктів і команда проєкту | `Controllers/ProjectsController.cs`, `Views/Projects/*` |
| CRUD призначень (M:N) | `Controllers/AssignmentsController.cs`, `Views/Assignments/*` |
| Дашборд | `Controllers/HomeController.cs`, `Views/Home/Index.cshtml` |

Додаткові можливості інтерфейсу: пошук без урахування регістру, фільтри за відділом, статусом і
пріоритетом, сортування, «швидке призначення» на сторінці проєкту, розрахунок завантаженості
співробітника (сума % у проєктах «В роботі»; понад 100% підсвічується червоним).

## 3. Сторінки для скриншотів у звіті

1. `/` — огляд (дашборд).
2. `/Projects` — список проєктів із фільтрами.
3. `/Projects/Details/2` — проєкт і його команда.
4. `/Employees` — список співробітників із завантаженістю.
5. `/Assignments/Create` — форма призначення співробітника.

Фрагменти коду для звіту: `EmployeesController.cs` (повний CRUD) і представлення
`Views/Employees/Index.cshtml` та `Views/Employees/_EmployeeForm.cshtml`.
