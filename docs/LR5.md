# ЛР5. ASP.NET Core Web API: патерн Repository та Swagger

Окремий проєкт **`src/ProjectManager.Api`** реалізує ту саму предметну область (співробітники ↔ проєкти,
багато-до-багатьох) у вигляді REST API. Він має власну БД SQLite `App_Data/projectmanager-api.db`, міграції
та демонстраційні дані.

```powershell
dotnet run --project src/ProjectManager.Api --launch-profile http
```

Swagger UI: http://localhost:5280/swagger (адреса `/` перенаправляє туди ж).

## 1. Структура

| Каталог | Вміст |
|---|---|
| `Models/Entities.cs` | сутності `Employee`, `Project`, `ProjectAssignment` та enum-и |
| `Data/ApiDbContext.cs`, `Data/DbSeeder.cs`, `Data/Migrations` | EF Core: конфігурація, складений ключ, каскадне видалення, демо-дані |
| `Repositories/Repository.cs` | узагальнений `IRepository<TEntity>` / `Repository<TEntity>` |
| `Repositories/EntityRepositories.cs` | `IEmployeeRepository`, `IProjectRepository`, `IAssignmentRepository` та їх реалізації |
| `Dtos/` | моделі запитів і відповідей з валідацією (`DataAnnotations`, `IValidatableObject`) і `Mapping` |
| `Controllers/` | `EmployeesController`, `ProjectsController`, `ProjectAssignmentsController` |

## 2. Патерн Repository

```csharp
public interface IRepository<TEntity> where TEntity : class
{
    Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken ct = default);
    Task<TEntity?> FindAsync(object[] keyValues, CancellationToken ct = default);
    Task AddAsync(TEntity entity, CancellationToken ct = default);
    void Update(TEntity entity);
    void Remove(TEntity entity);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<IReadOnlyList<Employee>> SearchAsync(EmployeeFilter filter, CancellationToken ct = default);
    Task<Employee?> GetWithProjectsAsync(int id, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, int? exceptId = null, CancellationToken ct = default);
    ...
}
```

Реєстрація в DI (`Program.cs`), один екземпляр на HTTP-запит:

```csharp
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
```

Контролери залежать лише від інтерфейсів репозиторіїв і не звертаються до `DbContext` напряму.

## 3. Кінцеві точки

| Метод | Маршрут | Опис | Коди відповіді |
|---|---|---|---|
| GET | `/api/employees?search=&department=&isActive=` | список співробітників | 200 |
| GET | `/api/employees/{id}` | співробітник з проєктами | 200, 404 |
| GET | `/api/employees/{id}/projects` | проєкти співробітника | 200, 404 |
| POST | `/api/employees` | створення | 201 + `Location`, 400, 409 (email зайнятий) |
| PUT | `/api/employees/{id}` | зміна | 204, 400, 404, 409 |
| DELETE | `/api/employees/{id}` | видалення (з призначеннями) | 204, 404 |
| GET | `/api/projects?search=&status=&priority=` | список проєктів | 200 |
| GET | `/api/projects/{id}` | проєкт з командою | 200, 404 |
| POST | `/api/projects` | створення | 201, 400 |
| PUT | `/api/projects/{id}` | зміна | 204, 400, 404 |
| DELETE | `/api/projects/{id}` | видалення | 204, 404 |
| GET | `/api/projects/{projectId}/assignments` | команда проєкту | 200, 404 |
| GET | `/api/projects/{projectId}/assignments/{employeeId}` | одне призначення | 200, 404 |
| POST | `/api/projects/{projectId}/assignments` | призначити співробітника | 201, 400, 404, 409 (вже призначений) |
| PUT | `/api/projects/{projectId}/assignments/{employeeId}` | змінити роль, дату чи зайнятість | 204, 400, 404 |
| DELETE | `/api/projects/{projectId}/assignments/{employeeId}` | зняти з проєкту | 204, 404 |

Призначення оформлено як залежний ресурс `/api/projects/{projectId}/assignments` за конвенцією
`/api/principalResource/{principalId}/dependentResource`.

Інші особливості:

* **Помилки** повертаються у форматі ProblemDetails (`application/problem+json`). Для 400 це
  `ValidationProblemDetails`, де помилки згруповано за полями й написано українською.
* **Enum-и** передаються рядками (`"InProgress"`).
* **Узгодження вмісту:** із заголовком `Accept: application/xml` відповідь надходить у XML.
* Усі дії асинхронні (`async`/`await`, `CancellationToken`).

## 4. Swagger

* Пакет **Swashbuckle.AspNetCore**: `AddSwaggerGen` створює OpenAPI-документ `/swagger/v1/swagger.json`,
  `UseSwaggerUI` відкриває інтерактивну сторінку `/swagger`.
* Описи операцій, параметрів, кодів відповіді й прикладів значень беруться з XML-коментарів `///`
  (`<GenerateDocumentationFile>true</GenerateDocumentationFile>`) та атрибутів `[ProducesResponseType]`.
* Swagger вмикається в середовищі Development, яке задає профіль `http` у `launchSettings.json`.

Приклади запитів є у файлі `src/ProjectManager.Api/ProjectManager.Api.http` (Visual Studio → «Send request»).

## 5. Скриншоти для звіту

1. Swagger UI з переліком усіх операцій.
2. `POST /api/employees` → «Try it out» → відповідь 201 із заголовком `location`.
3. `POST /api/employees` з некоректними даними → 400 з помилками за полями.
4. `GET /api/projects/1` → проєкт з командою.
5. `POST /api/projects/1/assignments` повторно → 409 Conflict.
