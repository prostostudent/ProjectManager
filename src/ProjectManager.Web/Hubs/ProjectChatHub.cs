using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using ProjectManager.Web.Models;
using ProjectManager.Web.Services;

namespace ProjectManager.Web.Hubs;

/// <summary>Методи, які сервер викликає на клієнтах (строго типізований хаб).</summary>
public interface IProjectChatClient
{
    /// <summary>Нове повідомлення (загальне або приватне).</summary>
    Task ReceiveMessage(ChatMessageDto message);

    /// <summary>Змінився список учасників онлайн.</summary>
    Task PresenceChanged(int projectId, IReadOnlyCollection<string> onlineUserIds);

    /// <summary>Хтось із учасників набирає повідомлення.</summary>
    Task UserTyping(int projectId, string userId, string userName);

    /// <summary>Користувача більше немає серед учасників проєкту — чат закривається.</summary>
    Task AccessRevoked(int projectId, string reason);
}

/// <summary>
/// ЛР4: хаб SignalR для чатів проєктів. Кожен проєкт — окрема група «project-{id}»,
/// тож повідомлення отримують лише учасники цього проєкту. Для приватних повідомлень кожне підключення
/// також додається до групи «project-{id}:user-{userId}».
/// Доступ: лише автентифіковані користувачі ([Authorize]) і лише учасники проєкту (перевірка в кожному методі).
/// </summary>
[Authorize]
public class ProjectChatHub : Hub<IProjectChatClient>
{
    public const string Route = "/hubs/project-chat";

    private readonly IProjectChatService _chat;
    private readonly ChatPresenceTracker _presence;
    private readonly ILogger<ProjectChatHub> _logger;

    public ProjectChatHub(IProjectChatService chat, ChatPresenceTracker presence, ILogger<ProjectChatHub> logger)
    {
        _chat = chat;
        _presence = presence;
        _logger = logger;
    }

    public static string ProjectGroup(int projectId) => $"project-{projectId}";

    public static string MemberGroup(int projectId, string userId) => $"project-{projectId}:user-{userId}";

    /// <summary>Кому доставити повідомлення: усій групі проєкту або лише відправнику й отримувачу.</summary>
    public static IProjectChatClient Recipients(IHubClients<IProjectChatClient> clients, ChatMessageDto message) =>
        message.RecipientId is null
            ? clients.Group(ProjectGroup(message.ProjectId))
            : clients.Groups(
                MemberGroup(message.ProjectId, message.SenderId ?? string.Empty),
                MemberGroup(message.ProjectId, message.RecipientId));

    // Ідентифікатор користувача з claim NameIdentifier (його встановлює ASP.NET Core Identity).
    private string UserId => Context.UserIdentifier ?? throw new HubException("Потрібна автентифікація.");

    /// <summary>Приєднатися до чату проєкту: перевірка участі, додавання до груп, історія повідомлень.</summary>
    public async Task<ChatJoinResult> JoinProject(int projectId)
    {
        var me = await EnsureMemberAsync(projectId);

        await Groups.AddToGroupAsync(Context.ConnectionId, ProjectGroup(projectId));
        await Groups.AddToGroupAsync(Context.ConnectionId, MemberGroup(projectId, me.UserId));

        var online = _presence.Join(projectId, Context.ConnectionId, me.UserId, me.Name);
        await Clients.Group(ProjectGroup(projectId)).PresenceChanged(projectId, online);

        _logger.LogInformation("Користувач {User} приєднався до чату проєкту {Project}", me.Name, projectId);

        return new ChatJoinResult(
            me.UserId,
            await _chat.GetMembersAsync(projectId),
            online,
            await _chat.GetHistoryAsync(projectId, me.UserId));
    }

    /// <summary>Вийти з чату проєкту (без закриття підключення).</summary>
    public async Task LeaveProject(int projectId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, ProjectGroup(projectId));
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, MemberGroup(projectId, UserId));
        var online = _presence.Leave(projectId, Context.ConnectionId);
        await Clients.Group(ProjectGroup(projectId)).PresenceChanged(projectId, online);
    }

    /// <summary>Загальне повідомлення — усім учасникам проєкту.</summary>
    public async Task SendMessage(int projectId, string text)
    {
        var me = await EnsureMemberAsync(projectId);
        var message = await _chat.SaveAsync(new ChatMessage
        {
            ProjectId = projectId,
            SenderId = me.UserId,
            SenderName = me.Name,
            Text = NormalizeText(text),
            SentAt = DateTime.UtcNow
        });

        await Clients.Group(ProjectGroup(projectId)).ReceiveMessage(message);
    }

    /// <summary>Приватне повідомлення одному з учасників проєкту.</summary>
    public async Task SendPrivateMessage(int projectId, string recipientUserId, string text)
    {
        var me = await EnsureMemberAsync(projectId);
        if (recipientUserId == me.UserId)
            throw new HubException("Не можна надіслати приватне повідомлення самому собі.");

        var recipient = await _chat.GetMemberAsync(projectId, recipientUserId)
            ?? throw new HubException("Отримувач не є учасником цього проєкту.");

        var message = await _chat.SaveAsync(new ChatMessage
        {
            ProjectId = projectId,
            SenderId = me.UserId,
            SenderName = me.Name,
            RecipientId = recipient.UserId,
            RecipientName = recipient.Name,
            Text = NormalizeText(text),
            SentAt = DateTime.UtcNow
        });

        // Лише відправнику (усі його вкладки) та отримувачу.
        await Clients.Groups(MemberGroup(projectId, me.UserId), MemberGroup(projectId, recipient.UserId))
            .ReceiveMessage(message);
    }

    /// <summary>Індикатор «набирає повідомлення…» для інших учасників групи.</summary>
    public async Task Typing(int projectId)
    {
        // Лише для підключень, які пройшли перевірку в JoinProject (без запиту до БД на кожне натискання).
        var me = _presence.Find(projectId, Context.ConnectionId);
        if (me is null) return;
        await Clients.OthersInGroup(ProjectGroup(projectId)).UserTyping(projectId, me.UserId, me.UserName);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        foreach (var (projectId, online) in _presence.Disconnect(Context.ConnectionId))
            await Clients.Group(ProjectGroup(projectId)).PresenceChanged(projectId, online);

        await base.OnDisconnectedAsync(exception);
    }

    private async Task<ChatMemberDto> EnsureMemberAsync(int projectId) =>
        await _chat.GetMemberAsync(projectId, UserId)
        ?? throw new HubException("Чат доступний лише учасникам цього проєкту.");

    private static string NormalizeText(string? text)
    {
        text = text?.Trim() ?? string.Empty;
        if (text.Length == 0) throw new HubException("Повідомлення порожнє.");
        if (text.Length > ChatMessage.MaxTextLength)
            throw new HubException($"Повідомлення задовге (максимум {ChatMessage.MaxTextLength} символів).");
        return text;
    }
}
