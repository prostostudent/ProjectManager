using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Models;

namespace ProjectManager.Web.Services;

// ---------- DTO, що передаються клієнтам SignalR (серіалізуються в JSON) ----------

public record ChatAttachmentDto(string Url, string FileName, long Size, bool IsImage);

public record ChatMessageDto(
    int Id,
    int ProjectId,
    string? SenderId,
    string SenderName,
    string? RecipientId,
    string? RecipientName,
    string? Text,
    DateTime SentAt,
    ChatAttachmentDto? Attachment);

/// <summary>Учасник чату: користувач, пов'язаний зі співробітником, призначеним до проєкту.</summary>
public record ChatMemberDto(string UserId, string Name, string Initials, string ProjectRole, string Position);

/// <summary>Відповідь хабу на JoinProject: хто я, учасники, онлайн, історія.</summary>
public record ChatJoinResult(
    string CurrentUserId,
    IReadOnlyList<ChatMemberDto> Members,
    IReadOnlyCollection<string> OnlineUserIds,
    IReadOnlyList<ChatMessageDto> History);

/// <summary>Проєкт у переліку «Мої чати».</summary>
public record ChatProjectOverview(
    int ProjectId,
    string ProjectName,
    ProjectStatus Status,
    string MyRole,
    int MembersCount,
    int MessagesCount,
    ChatMessageDto? LastMessage);

/// <summary>
/// ЛР4: правила доступу до чатів проєктів і робота з історією повідомлень.
/// Учасник чату проєкту — користувач, обліковий запис якого пов'язаний з активним співробітником,
/// призначеним до цього проєкту, і який не заблокований.
/// </summary>
public interface IProjectChatService
{
    Task<IReadOnlyList<ChatMemberDto>> GetMembersAsync(int projectId);
    Task<ChatMemberDto?> GetMemberAsync(int projectId, string userId);
    Task<bool> IsMemberAsync(int projectId, string userId);
    Task<IReadOnlyList<ChatProjectOverview>> GetUserProjectsAsync(string userId);
    Task<IReadOnlyList<ChatMessageDto>> GetHistoryAsync(int projectId, string userId, int take = 100);
    Task<ChatMessage?> FindVisibleMessageAsync(int messageId, string userId);
    Task<ChatMessageDto> SaveAsync(ChatMessage message);
    Task<string?> GetUserIdForEmployeeAsync(int employeeId);
}

public class ProjectChatService : IProjectChatService
{
    private readonly AppDbContext _db;
    private readonly LinkGenerator _links;

    public ProjectChatService(AppDbContext db, LinkGenerator links)
    {
        _db = db;
        _links = links;
    }

    public async Task<IReadOnlyList<ChatMemberDto>> GetMembersAsync(int projectId)
    {
        var rows = await (
                from a in _db.ProjectAssignments
                where a.ProjectId == projectId && a.Employee!.IsActive
                join u in _db.Users on (int?)a.EmployeeId equals u.EmployeeId
                select new
                {
                    u.Id,
                    u.LockoutEnd,
                    a.Employee!.FirstName,
                    a.Employee.LastName,
                    a.Role,
                    a.Employee.Position
                })
            .AsNoTracking()
            .ToListAsync();

        // LockoutEnd (DateTimeOffset) перевіряємо в пам'яті: SQLite не порівнює DateTimeOffset у SQL.
        return rows
            .Where(r => !IsLockedOut(r.LockoutEnd))
            .OrderBy(r => r.LastName).ThenBy(r => r.FirstName)
            .Select(r => new ChatMemberDto(r.Id, $"{r.FirstName} {r.LastName}",
                Infrastructure.UiHelpers.Initials(r.FirstName, r.LastName), r.Role, r.Position))
            .ToList();
    }

    public async Task<ChatMemberDto?> GetMemberAsync(int projectId, string userId) =>
        (await GetMembersAsync(projectId)).FirstOrDefault(m => m.UserId == userId);

    public async Task<bool> IsMemberAsync(int projectId, string userId) =>
        await GetMemberAsync(projectId, userId) is not null;

    public async Task<IReadOnlyList<ChatProjectOverview>> GetUserProjectsAsync(string userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user?.EmployeeId is null || IsLockedOut(user.LockoutEnd)) return [];

        var assignments = await _db.ProjectAssignments
            .Where(a => a.EmployeeId == user.EmployeeId && a.Employee!.IsActive)
            .Include(a => a.Project)
            .AsNoTracking()
            .ToListAsync();

        var result = new List<ChatProjectOverview>();
        foreach (var a in assignments.OrderBy(a => a.Project!.Name))
        {
            var visible = VisibleTo(_db.ChatMessages.Where(m => m.ProjectId == a.ProjectId), userId);
            var last = await visible.OrderByDescending(m => m.Id).AsNoTracking().FirstOrDefaultAsync();

            result.Add(new ChatProjectOverview(
                a.ProjectId,
                a.Project!.Name,
                a.Project.Status,
                a.Role,
                (await GetMembersAsync(a.ProjectId)).Count,
                await visible.CountAsync(),
                last is null ? null : ToDto(last)));
        }
        return result;
    }

    public async Task<IReadOnlyList<ChatMessageDto>> GetHistoryAsync(int projectId, string userId, int take = 100)
    {
        var messages = await VisibleTo(_db.ChatMessages.Where(m => m.ProjectId == projectId), userId)
            .OrderByDescending(m => m.Id)
            .Take(take)
            .AsNoTracking()
            .ToListAsync();

        messages.Reverse(); // від старих до нових
        return messages.Select(ToDto).ToList();
    }

    public async Task<ChatMessage?> FindVisibleMessageAsync(int messageId, string userId) =>
        await VisibleTo(_db.ChatMessages.Where(m => m.Id == messageId), userId)
            .AsNoTracking()
            .FirstOrDefaultAsync();

    public async Task<ChatMessageDto> SaveAsync(ChatMessage message)
    {
        _db.ChatMessages.Add(message);
        await _db.SaveChangesAsync();
        return ToDto(message);
    }

    public Task<string?> GetUserIdForEmployeeAsync(int employeeId) =>
        _db.Users.Where(u => u.EmployeeId == employeeId).Select(u => u.Id).FirstOrDefaultAsync();

    /// <summary>Загальні повідомлення + приватні, де користувач є відправником або отримувачем.</summary>
    private static IQueryable<ChatMessage> VisibleTo(IQueryable<ChatMessage> query, string userId) =>
        query.Where(m => m.RecipientId == null || m.RecipientId == userId || m.SenderId == userId);

    private static bool IsLockedOut(DateTimeOffset? lockoutEnd) =>
        lockoutEnd.HasValue && lockoutEnd.Value > DateTimeOffset.UtcNow;

    private ChatMessageDto ToDto(ChatMessage m) => new(
        m.Id,
        m.ProjectId,
        m.SenderId,
        m.SenderName,
        m.RecipientId,
        m.RecipientName,
        m.Text,
        DateTime.SpecifyKind(m.SentAt, DateTimeKind.Utc), // SQLite повертає Kind=Unspecified; для JS потрібен суфікс Z
        m.HasAttachment
            ? new ChatAttachmentDto(
                _links.GetPathByAction("Attachment", "Chat", new { id = m.Id }) ?? $"/Chat/Attachment/{m.Id}",
                m.AttachmentName ?? "file",
                m.AttachmentSize ?? 0,
                m.IsImage)
            : null);
}
