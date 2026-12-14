# ЛР3. Автентифікація та авторизація користувачів

До проєкту `src/ProjectManager.Web` додано ASP.NET Core Identity з індивідуальними обліковими записами, які
зберігаються в БД проєкту.

## 1. Identity та БД

* `Models/ApplicationUser.cs`: `IdentityUser` з додатковими полями `FullName` і `RegisteredAt`.
* `Data/AppDbContext.cs` успадковує `IdentityDbContext<ApplicationUser>`, тому таблиці `AspNetUsers`,
  `AspNetRoles`, `AspNetUserRoles` та інші створює міграція `AddIdentity` в тій самій БД, де лежать
  співробітники й проєкти.
* `Data/IdentitySeeder.cs` під час запуску створює ролі `Admin`, `Manager`, `User` і першого адміністратора
  (розділ `SeedAdmin` в `appsettings.json`; це демонстраційні дані, у реальному розгортанні їх слід винести в
  User Secrets або змінні середовища).

Налаштування в `Program.cs`:

```csharp
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        ...
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<UkrainianIdentityErrorDescriber>();   // повідомлення Identity українською

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.CanEdit,   p => p.RequireAuthenticatedUser())
    .AddPolicy(Policies.CanDelete, p => p.RequireRole(AppRoles.Admin, AppRoles.Manager))
    .AddPolicy(Policies.AdminOnly, p => p.RequireRole(AppRoles.Admin));
...
app.UseAuthentication();
app.UseAuthorization();
```

## 2. Вхід і самостійна реєстрація

`Controllers/AccountController.cs`:

| Дія | Опис |
|---|---|
| `Register` | реєстрація (ПІБ, email, пароль + підтвердження); новий користувач отримує роль `User` і одразу входить |
| `Login` | вхід за email і паролем, «Запам'ятати мене», блокування після 5 невдалих спроб |
| `Logout` | вихід (POST з antiforgery-токеном) і очищення сесії |
| `Profile`, `ChangePassword` | профіль, ролі та зміна власного пароля |
| `AccessDenied` | сторінка «Доступ заборонено» (HTTP 403) |

## 3. Розмежування доступу

| Роль | Перегляд | Додавання / редагування | Видалення | Адмін-панель |
|---|:-:|:-:|:-:|:-:|
| Гість | ✔ | — (перенаправлення на вхід) | — | — |
| Користувач (`User`) | ✔ | ✔ | — | — |
| Менеджер (`Manager`) | ✔ | ✔ | ✔ | — |
| Адміністратор (`Admin`) | ✔ | ✔ | ✔ | ✔ |

* Контролери `Employees`, `Projects`, `Assignments` мають `[Authorize(Policy = Policies.CanEdit)]`, дії
  перегляду позначено `[AllowAnonymous]`, а видалення `[Authorize(Policy = Policies.CanDelete)]`.
* У представленнях кнопки «Додати», «Редагувати» та «Видалити» показуються лише тим, кому дія дозволена
  (`_ViewStart.cshtml` обчислює `ViewData["CanEdit"]` / `ViewData["CanDelete"]` через `IAuthorizationService`).

## 4. Адмін-панель (лише для ролі Admin)

`Controllers/AdminController.cs` з атрибутом `[Authorize(Policy = Policies.AdminOnly)]`:

* список користувачів з пошуком, фільтром за роллю та статистикою;
* створення користувача адміністратором, редагування ПІБ, email і ролей;
* скидання пароля, блокування та розблокування, видалення;
* керування ролями: перелік із кількістю користувачів, створення та видалення нестандартних ролей.

Захист від помилок адміністратора: не можна зняти роль `Admin`, заблокувати чи видалити власний обліковий запис,
а також видалити останнього адміністратора.

## 5. Скриншоти для звіту

1. `/Account/Register`: форма реєстрації з помилками валідації (наприклад, короткий пароль).
2. `/Account/Login`: вхід; у меню праворуч ім'я користувача та його ролі.
3. Гість на `/Projects`: немає кнопок редагування; `/Projects/Create` перенаправляє на сторінку входу.
4. Користувач із роллю `User` на `/Admin`: «Доступ заборонено».
5. `/Admin` і `/Admin/Edit/{id}`: адмін-панель зі списком користувачів і редагуванням ролей.

Демонстраційний адміністратор: `admin@pm.local` / `Admin123!` (з `appsettings.json`).
