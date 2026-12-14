# ЛР2. Використання сесій для тимчасового зберігання даних

До проєкту ЛР1 (`src/ProjectManager.Web`) додано валідацію на рівні моделі та збереження даних форм у сесії.

## 1. Валідація даних на рівні моделі

| Модель | Атрибути |
|---|---|
| `Models/Employee.cs` | `[Required]`, `[StringLength]`, `[RegularExpression]` (лише літери в ПІБ; телефон `+380XXXXXXXXX`), `[EmailAddress]`, `[Remote]` (унікальність email, дія `EmployeesController.VerifyEmail`), `[EnumDataType]`, власний `[NotInFuture]` |
| `Models/Project.cs` | `[Required]`, `[StringLength]`, `[Range]` (бюджет), `[EnumDataType]`, власний `[DateNotEarlierThan(nameof(StartDate))]`, **`IValidatableObject`** (бізнес-правила для кількох полів) |
| `Models/ProjectAssignment.cs` | `[Required]`, `[Range(1, 100)]` (зайнятість), `[Range(1, ∞)]` (обрано співробітника/проєкт), `[StringLength]` |

Власні атрибути валідації (каталог `Validation/`) реалізують `IClientModelValidator`, тому працюють і на
сервері, і в браузері:

* `NotInFutureAttribute`: дата прийому не може бути в майбутньому;
* `DateNotEarlierThanAttribute`: дата завершення не раніше за дату початку.

Клієнтські адаптери та українські повідомлення jQuery Validate містяться у `wwwroot/js/validation-adapters.js`.
Повідомлення помилок зв'язування моделі (`ModelBindingMessageProvider`) також українізовано в `Program.cs`.

Підтримка валідації в представленнях:

* `asp-validation-for` біля кожного поля;
* `asp-validation-summary="ModelOnly"` для помилок рівня моделі (наприклад, «Для завершеного проєкту потрібно
  вказати дату завершення»);
* `_ValidationScriptsPartial` (jQuery Validation Unobtrusive) для миттєвої перевірки на клієнті.

## 2. Сесія

Налаштування в `Program.cs`:

```csharp
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".ProjectManager.Session";
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddScoped<IFormDraftService, SessionFormDraftService>();
...
app.UseSession();   // до UseAuthorization
```

Компоненти сесії:

| Компонент | Призначення |
|---|---|
| `Infrastructure/SessionExtensions.cs` | `SetObject<T>` / `GetObject<T>`: зберігання об'єктів у сесії у форматі JSON |
| `Services/FormDraftService.cs` | `IFormDraftService` / `SessionFormDraftService`: чернетки форм (`FormDraft<T>`), ключі `DraftKeys`, індекс чернеток |
| `ViewComponents/SessionDraftsViewComponent.cs` | індикатор «Чернетки (N)» у меню зі списком незбережених форм |
| `wwwroot/js/draft-autosave.js` | автозбереження введених даних у сесію (fetch → `SaveDraft`) |

### Сценарій редагування (вимога 1)

1. `GET /Projects/Edit/2` завантажує дані з БД і **кладе їх у сесію** (`Draft:Project:Edit:2`).
2. Усі зміни під час редагування автоматично зберігаються **лише в сесію** (або кнопкою «Зберегти чернетку в
   сесії»). Якщо піти зі сторінки й повернутися, форма відновиться із сесії.
3. Запис у БД відбувається **тільки після натискання «Записати в БД»** (`POST Edit`), а сесію після запису
   очищено. «Скасувати зміни» видаляє чернетку.

### Сценарій створення (вимога 3)

`/Employees/Create` і `/Projects/Create`: введені дані зберігаються в сесії на час заповнення, зокрема коли
форма невалідна. Після успішного запису в БД чернетку з сесії видаляється (`_drafts.Remove(...)`).

## 3. Скриншоти для звіту

* `/Employees/Create`: ввести «Іван2», email `olena.kovalenko@pm.local` (вже існує), телефон `067-123`,
  дату прийому з майбутнього й натиснути «Створити».
* `/Projects/Edit/1`: дата завершення раніше за дату початку; статус «Завершено» без дати завершення.
* `/Assignments/Create`: зайнятість 150%.
* Банер «Форму відновлено з сесії…» та меню «Чернетки».
