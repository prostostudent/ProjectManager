# ЛР6. Мікросервісна архітектура

Функціональність Web API з ЛР5 розділено на три незалежні мікросервіси, по одному на кожну модель.
Перед ними стоїть API Gateway: це єдина зовнішня точка доступу.

```powershell
powershell -ExecutionPolicy Bypass -File .\run-microservices.ps1
```

Скрипт збирає рішення і запускає чотири процеси в окремих вікнах. Параметр `-ExecutionPolicy Bypass`
дозволяє запуск скрипта лише для цього процесу, системне налаштування не змінюється. Після запуску:

* Swagger шлюзу: http://localhost:5100/swagger (у списку «Select a definition» є всі три сервіси);
* стан сервісів: http://localhost:5100/health.

Кожен сервіс можна запустити й окремо, наприклад
`dotnet run --project microservices/ProjectManager.EmployeesService --launch-profile http`.
У Visual Studio для цього є Solution → Configure Startup Projects → Multiple startup projects.

## 1. Архітектура

```mermaid
flowchart LR
    client["Клієнт<br/>(Swagger UI, браузер, Postman)"]

    subgraph gateway["API Gateway :5100 (YARP)"]
        routes["Маршрутизація<br/>/api/employees/**<br/>/api/projects/**<br/>…/assignments/**"]
    end

    subgraph emp["Employees Service :5101"]
        empApi["EmployeesController"] --> empRepo["EmployeeRepository"]
        empRepo --> empDb[("employees.db")]
    end

    subgraph proj["Projects Service :5102"]
        projApi["ProjectsController"] --> projRepo["ProjectRepository"]
        projRepo --> projDb[("projects.db")]
    end

    subgraph asg["Assignments Service :5103"]
        asgApi["ProjectAssignmentsController<br/>EmployeeAssignmentsController"] --> asgRepo["AssignmentRepository"]
        asgRepo --> asgDb[("assignments.db")]
    end

    client --> routes
    routes --> empApi
    routes --> projApi
    routes --> asgApi

    asgApi -. "GET /api/employees/{id}<br/>(перевірка, імена)" .-> empApi
    asgApi -. "GET /api/projects/{id}" .-> projApi
    empApi -. "DELETE /internal/employees/{id}/assignments" .-> asgApi
    projApi -. "DELETE /internal/projects/{id}/assignments" .-> asgApi
```

| Проєкт | Порт | Відповідальність | Власні дані |
|---|---|---|---|
| `ProjectManager.EmployeesService` | 5101 | CRUD співробітників | `App_Data/employees.db` |
| `ProjectManager.ProjectsService` | 5102 | CRUD проєктів | `App_Data/projects.db` |
| `ProjectManager.AssignmentsService` | 5103 | зв'язок «співробітник ↔ проєкт» (багато-до-багатьох) | `App_Data/assignments.db` |
| `ProjectManager.ApiGateway` | 5100 | маршрутизація, зведений Swagger, `/health` | немає |
| `ProjectManager.BuildingBlocks` | — | спільна інфраструктура: `IRepository<T>`, ProblemDetails, Swagger, health checks | немає |

### Принципи

* **Database per service.** Кожен сервіс має власну БД SQLite, свій `DbContext`, міграції та демо-дані.
  Інший сервіс не звертається до чужої БД. Сервіс призначень зберігає лише `EmployeeId` і `ProjectId`,
  без зовнішніх ключів між базами.
* **Взаємодія через HTTP.** Типізовані клієнти створюються через `IHttpClientFactory`
  (`AddHttpClient<EmployeesClient>`). Адреси сервісів задано в `appsettings.json` (розділ `Services`),
  а не в коді.
* **Слабка зв'язаність.** Сервіси не мають спільних доменних класів. Сервіс призначень має власні мінімальні
  контракти `EmployeeInfo` і `ProjectInfo`, тобто лише ті поля, які йому потрібні.
* **Шлюз без бізнес-логіки.** API Gateway на YARP лише маршрутизує запити. Правила предметної області
  залишаються в сервісах.
* **Патерн Repository** у кожному сервісі: `IRepository<T>` / `EfRepository<T, TContext>` з BuildingBlocks
  плюс специфічні репозиторії (`IEmployeeRepository`, `IProjectRepository`, `IAssignmentRepository`).

## 2. Взаємодія сервісів

### Призначення співробітника до проєкту

```mermaid
sequenceDiagram
    participant C as Клієнт
    participant G as API Gateway
    participant A as Assignments Service
    participant P as Projects Service
    participant E as Employees Service

    C->>G: POST /api/projects/1/assignments {employeeId: 5, ...}
    G->>A: той самий запит (YARP)
    A->>P: GET /api/projects/1
    P-->>A: 200 {id, name, status}
    A->>E: GET /api/employees/5
    E-->>A: 200 {id, fullName, isActive}
    A->>A: перевірка дубліката, збереження в assignments.db
    A-->>G: 201 Created (Location: http://localhost:5100/...)
    G-->>C: 201 Created
```

| Ситуація | Відповідь |
|---|---|
| проєкт не існує | 404 |
| співробітника не знайдено або він не працює | 400 з помилкою поля `EmployeeId` |
| співробітник уже в команді | 409 |
| сервіс проєктів або співробітників недоступний | **503** «Залежний сервіс недоступний» |

### Видалення співробітника або проєкту

Після видалення співробітника його сервіс викликає `DELETE /internal/employees/{id}/assignments` у сервісі
призначень. Для проєкту це `DELETE /internal/projects/{id}/assignments`. Так призначення не посилаються
на неіснуючі записи.

Маршрути `/internal/**` не опубліковано в шлюзі (через шлюз вони дають 404) і приховано в Swagger.

### Відмовостійкість

* Якщо сервіс співробітників зупинено, `GET /api/projects/1/assignments` однаково повертає команду, але з
  `employeeName: null`. Імена — додаткові дані, без них відповідь залишається корисною.
* Операції, яким потрібна перевірка, тобто створення призначення, повертають 503.
* YARP раз на 10 с перевіряє `GET /health` кожного сервісу. `GET http://localhost:5100/health` показує
  стан усіх сервісів: `Healthy` або `Degraded` з кодом 503.
* Тайм-аут міжсервісних запитів становить 5 с.

### Адреси за шлюзом

YARP передає заголовки `X-Forwarded-Host/Proto`, а сервіси обробляють їх через `UseForwardedHeaders`.
Тому заголовок `Location` у відповіді 201 указує на шлюз (`http://localhost:5100/api/employees/10`),
а не на внутрішню адресу сервісу.

## 3. Маршрути шлюзу (`ApiGateway/appsettings.json`)

| Маршрут | Сервіс |
|---|---|
| `/api/employees/{employeeId}/assignments` | Assignments |
| `/api/projects/{projectId}/assignments/{**rest}` | Assignments |
| `/api/employees/{**rest}` | Employees |
| `/api/projects/{**rest}` | Projects |
| `/swagger/{service}/v1/swagger.json` | відповідний сервіс, шлях `/swagger/v1/swagger.json` |

Конкретніший шаблон має вищий пріоритет, тому `/api/projects/1/assignments` потрапляє до сервісу
призначень, а `/api/projects/1` — до сервісу проєктів. Для клієнта API має ті самі адреси, що й у ЛР5.

## 4. Кінцеві точки (через шлюз)

| Сервіс | Метод і маршрут |
|---|---|
| Employees | `GET /api/employees?search=&department=&isActive=&ids=`, `GET /api/employees/{id}`, `POST /api/employees`, `PUT /api/employees/{id}`, `DELETE /api/employees/{id}` |
| Projects | `GET /api/projects?search=&status=&priority=&ids=`, `GET /api/projects/{id}`, `POST /api/projects`, `PUT /api/projects/{id}`, `DELETE /api/projects/{id}` |
| Assignments | `GET /api/projects/{projectId}/assignments`, `GET/PUT/DELETE /api/projects/{projectId}/assignments/{employeeId}`, `POST /api/projects/{projectId}/assignments`, `GET /api/employees/{employeeId}/assignments` |

Валідація, ProblemDetails українською та коди відповідей такі самі, як у ЛР5. Відповідь про помилку
додатково містить поле `service` з назвою сервісу, який її сформував.

## 5. Перевірка (виконано)

* Через шлюз: 9 співробітників, пошук «КОВАЛ», фільтр проєктів за статусом, команда проєкту 1 з іменами з
  сервісу співробітників.
* Створення призначення повертає 201 з `Location` на шлюз. Повторне створення дає 409, неактивний або
  неіснуючий співробітник — 400, неіснуючий проєкт — 404, некоректні дані — 400 з помилками за полями.
  PUT повертає 204, DELETE — 204, а повторний DELETE — 404.
* Створено співробітника й призначено до проєктів 1 і 2. Після видалення співробітника обидва призначення
  зникли. Після видалення нового проєкту його команду також видалено.
* `DELETE /internal/...` через шлюз повертає 404.
* Сервіс співробітників зупинено. Команда проєкту повертається з `employeeName: null`, POST призначення дає 503,
  `/api/employees` через шлюз — 502, `/health` показує `Degraded`. Після запуску сервісу стан знову `Healthy`.

## 6. Скриншоти для звіту

1. Чотири вікна запущених сервісів (після `run-microservices.ps1`).
2. Swagger шлюзу з обраним кожним із трьох сервісів.
3. `POST /api/projects/1/assignments` через шлюз → 201.
4. `GET http://localhost:5100/health`, коли всі сервіси працюють, і коли сервіс співробітників зупинено.
5. Команда проєкту при зупиненому сервісі співробітників (`employeeName: null`) та 503 при спробі призначення.
