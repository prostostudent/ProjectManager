using Microsoft.AspNetCore.SignalR;
using ProjectManager.Web.Hubs;

namespace ProjectManager.Web.Services;

/// <summary>
/// ЛР4: надсилання подій чату поза хабом — з контролерів через <see cref="IHubContext{THub,T}"/>.
/// Використовується для повідомлень із вкладеннями (файли завантажуються звичайним HTTP POST)
/// і для відкликання доступу, коли користувач перестає бути учасником проєкту.
/// </summary>
public class ProjectChatNotifier
{
    private readonly IHubContext<ProjectChatHub, IProjectChatClient> _hub;
    private readonly IProjectChatService _chat;
    private readonly ChatPresenceTracker _presence;

    public ProjectChatNotifier(
        IHubContext<ProjectChatHub, IProjectChatClient> hub,
        IProjectChatService chat,
        ChatPresenceTracker presence)
    {
        _hub = hub;
        _chat = chat;
        _presence = presence;
    }

    public Task BroadcastAsync(ChatMessageDto message) =>
        ProjectChatHub.Recipients(_hub.Clients, message).ReceiveMessage(message);

    /// <summary>
    /// Перевірити відкриті чати користувача: якщо він більше не учасник проєкту (зняли з проєкту,
    /// відв'язали від співробітника, заблокували), — вилучити його підключення з груп і закрити чат.
    /// </summary>
    public async Task RefreshAccessAsync(string? userId)
    {
        if (string.IsNullOrEmpty(userId)) return;

        foreach (var (projectId, connectionId) in _presence.ConnectionsOf(userId))
        {
            if (await _chat.IsMemberAsync(projectId, userId)) continue;

            await _hub.Groups.RemoveFromGroupAsync(connectionId, ProjectChatHub.ProjectGroup(projectId));
            await _hub.Groups.RemoveFromGroupAsync(connectionId, ProjectChatHub.MemberGroup(projectId, userId));
            await _hub.Clients.Client(connectionId)
                .AccessRevoked(projectId, "Ви більше не є учасником цього проєкту, тому чат закрито.");

            var online = _presence.Leave(projectId, connectionId);
            await _hub.Clients.Group(ProjectChatHub.ProjectGroup(projectId)).PresenceChanged(projectId, online);
        }
    }

    public async Task RefreshAccessForEmployeeAsync(int employeeId) =>
        await RefreshAccessAsync(await _chat.GetUserIdForEmployeeAsync(employeeId));
}
