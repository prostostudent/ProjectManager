# ЛР4. SignalR: чат для обговорення завдань у проєктах

**Варіант 4.** Для кожного проєкту створено чат SignalR, у якому члени команди спілкуються в реальному часі.
Чат доступний лише учасникам свого проєкту.

## 1. Хто є учасником проєкту

Обліковий запис Identity (ЛР3) пов'язується зі співробітником: `ApplicationUser.EmployeeId`, зв'язок 1:1.
Цей зв'язок встановлює адміністратор у формі «Адмін-панель → Користувачі → Редагувати», поле «Співробітник».
Учасник чату проєкту — користувач, для якого виконуються всі умови:

1. обліковий запис пов'язаний зі співробітником;
2. співробітника призначено до проєкту (`ProjectAssignment`);
3. співробітник активний (`IsActive`), а обліковий запис не заблокований.

Самостійна реєстрація не прив'язує користувача до співробітника автоматично: email не підтверджується, тож інакше
будь-хто міг би зареєструватися з чужою адресою й читати закритий чат.

Перевірку виконує `Services/ProjectChatService.cs` (`GetMembersAsync`, `IsMemberAsync`). Вона повторюється в
**кожному** методі хабу, під час завантаження й видачі файлів, а також на сторінці чату.

## 2. Хаб `Hubs/ProjectChatHub.cs`

```csharp
[Authorize]                                        // лише автентифіковані (cookie Identity)
public class ProjectChatHub : Hub<IProjectChatClient>
{
    public static string ProjectGroup(int projectId) => $"project-{projectId}";
    public static string MemberGroup(int projectId, string userId) => $"project-{projectId}:user-{userId}";

    public async Task<ChatJoinResult> JoinProject(int projectId)
    {
        var me = await EnsureMemberAsync(projectId);           // HubException, якщо не учасник
        await Groups.AddToGroupAsync(Context.ConnectionId, ProjectGroup(projectId));
        await Groups.AddToGroupAsync(Context.ConnectionId, MemberGroup(projectId, me.UserId));
        ...
        return new ChatJoinResult(me.UserId, members, online, history);
    }

    public async Task SendMessage(int projectId, string text)              // загальне
        => ... await Clients.Group(ProjectGroup(projectId)).ReceiveMessage(message);

    public async Task SendPrivateMessage(int projectId, string recipientUserId, string text)  // приватне
        => ... await Clients.Groups(MemberGroup(projectId, me.UserId), MemberGroup(projectId, recipientUserId))
                            .ReceiveMessage(message);

    public async Task Typing(int projectId)                                  // «набирає…»
        => await Clients.OthersInGroup(ProjectGroup(projectId)).UserTyping(projectId, me.UserId, me.UserName);
}
```

* **Кожен проєкт — окрема група** `project-{id}`, тому загальне повідомлення отримують лише учасники цього проєкту.
* **Приватні повідомлення** надходять лише в групи `project-{id}:user-{userId}` відправника й отримувача.
  Отримувач теж має бути учасником проєкту.
* Хаб **строго типізований**: інтерфейс `IProjectChatClient` містить методи `ReceiveMessage`, `PresenceChanged`,
  `UserTyping` і `AccessRevoked`.
* **Присутність** відстежує `Services/ChatPresenceTracker.cs` (Singleton): хто з учасників зараз онлайн.
  `OnDisconnectedAsync` прибирає підключення з цього списку.
* Повідомлення зберігаються в таблиці `ChatMessages` (міграція `AddProjectChat`), тож історію видно після
  перезавантаження сторінки. Кожен користувач бачить загальні повідомлення та приватні, де він відправник або отримувач.

Налаштування в `Program.cs`:

```csharp
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
    options.KeepAliveInterval = TimeSpan.FromSeconds(15);
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(30);
    options.MaximumReceiveMessageSize = 32 * 1024;
});
...
app.MapHub<ProjectChatHub>("/hubs/project-chat");
```

## 3. Передавання зображень і файлів

Великі файли не передаються через WebSocket. Їх надсилає звичайний `POST /Chat/Upload` (multipart, з
antiforgery-токеном), а повідомлення про файл сервер розсилає учасникам через `IHubContext`
(`Services/ProjectChatNotifier.cs`).

```mermaid
sequenceDiagram
    participant A as Олена (браузер)
    participant C as ChatController
    participant H as IHubContext / ProjectChatHub
    participant B as Учасники проєкту
    A->>C: POST /Chat/Upload (файл, текст, отримувач)
    C->>C: учасник? тип ≤ 10 МБ? → App_Data/uploads/chat/project-1/{guid}.png
    C->>H: BroadcastAsync(message)
    H-->>B: ReceiveMessage (група project-1 або приватні групи)
    H-->>A: ReceiveMessage
    B->>C: GET /Chat/Attachment/8 (перевірка доступу)
```

* Дозволено зображення (jpg, png, gif, webp, bmp) і документи (pdf, txt, csv, doc(x), xls(x), ppt(x), odt, ods,
  zip, rar, 7z) розміром до 10 МБ.
* Файли зберігаються **поза `wwwroot`** під згенерованим ім'ям. `GET /Chat/Attachment/{id}` віддає файл лише тим,
  хто бачить повідомлення: приватний файл чужої розмови дає 404, а не-учасник проєкту отримує «Доступ заборонено».
  Тип вмісту визначається за розширенням, додається заголовок `X-Content-Type-Options: nosniff`. Зображення
  показуються в чаті, інші файли завантажуються.

## 4. Відкликання доступу

Якщо користувач перестає бути учасником, `ProjectChatNotifier.RefreshAccessAsync` вилучає його підключення з груп
і надсилає `AccessRevoked`, після чого чат у браузері закривається. Це відбувається, коли користувача знімають з
проєкту, видаляють або звільняють співробітника, адміністратор змінює прив'язку, блокує чи видаляє користувача.

## 5. Клієнт

* Бібліотека `wwwroot/lib/microsoft-signalr/signalr.min.js` (npm-пакет `@microsoft/signalr` 10.0.11).
* `wwwroot/js/project-chat.js`: `HubConnectionBuilder().withUrl("/hubs/project-chat").withAutomaticReconnect()`.
  Після перепідключення клієнт знову викликає `JoinProject`. Текст повідомлень вставляється лише через
  `textContent`, що захищає від XSS.
* Сторінки:
  * `/Chat`: «Чати проєктів», перелік чатів користувача з останнім повідомленням;
  * `/Chat/Project/{id}`: чат зі списком учасників (онлайн або ні), вибором «Кому», вкладенням файлу та
    індикатором «набирає…»;
  * на сторінці проєкту кнопка «Чат проєкту» є лише в учасників, решта бачить «Чат лише для учасників».

## 6. Демонстраційні облікові записи

Розділ `DemoUsers` в `appsettings.json`; пароль для всіх: `Demo123!`.

| Email | Роль | Проєкти з чатом |
|---|---|---|
| `olena.kovalenko@pm.local` | Менеджер | CRM, Мобільний застосунок |
| `andrii.shevchuk@pm.local` | Користувач | CRM, Мобільний застосунок |
| `maria.bondarenko@pm.local` | Користувач | CRM, Мобільний застосунок, Корпоративний портал |
| `taras.lysenko@pm.local` | Користувач | лише Мобільний застосунок |
| `admin@pm.local` | Адміністратор | немає: не пов'язаний зі співробітником |

## 7. Як перевірити

1. Відкрийте два різні браузери або звичайне й приватне вікно, щоб cookie не перетиналися.
2. В одному увійдіть як Олена, у другому як Марія, і в обох відкрийте «Чати» → «CRM для відділу продажів».
3. Надішліть загальне повідомлення: воно миттєво з'явиться в обох вікнах.
4. Натисніть на учасника праворуч або оберіть «Приватно: …» і надішліть приватне повідомлення. Андрій його не побачить.
5. Прикріпіть зображення: воно з'явиться в чаті. Прикріпіть файл: з'явиться посилання для завантаження.
6. Увійдіть як Тарас і відкрийте `/Chat/Project/1`: «Чат недоступний» (HTTP 403).
7. Як менеджер зніміть учасника з проєкту, поки його чат відкритий: у нього з'явиться «доступ закрито».

## 8. Скриншоти для звіту

* `/Chat/Project/1` у двох вікнах (загальні та приватні повідомлення, зображення, файл, список онлайн);
* `/Chat`: перелік чатів користувача;
* «Чат недоступний» для не-учасника;
* «Адмін-панель → Редагувати користувача» з полем «Співробітник».
