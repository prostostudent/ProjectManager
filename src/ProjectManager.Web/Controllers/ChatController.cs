using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjectManager.Web.Data;
using ProjectManager.Web.Models;
using ProjectManager.Web.Services;

namespace ProjectManager.Web.Controllers;

/// <summary>
/// ЛР4: сторінки чатів проєктів, завантаження та видача вкладень.
/// Обмін повідомленнями в реальному часі відбувається через <see cref="Hubs.ProjectChatHub"/>.
/// </summary>
[Authorize]
public class ChatController : Controller
{
    private readonly AppDbContext _db;
    private readonly IProjectChatService _chat;
    private readonly ProjectChatNotifier _notifier;
    private readonly ChatFileStorage _files;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChatController(AppDbContext db, IProjectChatService chat, ProjectChatNotifier notifier,
        ChatFileStorage files, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _chat = chat;
        _notifier = notifier;
        _files = files;
        _userManager = userManager;
    }

    private string CurrentUserId => _userManager.GetUserId(User)!;

    // GET: /Chat — чати проєктів, у яких бере участь поточний користувач.
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        ViewBag.Employee = user.EmployeeId is null
            ? null
            : await _db.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == user.EmployeeId);

        return View(await _chat.GetUserProjectsAsync(user.Id));
    }

    // GET: /Chat/Project/5 — сторінка чату проєкту (лише для учасників).
    public async Task<IActionResult> Project(int id)
    {
        var project = await _db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return NotFound();

        if (!await _chat.IsMemberAsync(id, CurrentUserId))
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return View("NotMember", project);
        }

        return View(project);
    }

    // POST: /Chat/Upload — повідомлення з вкладенням (зображення або файл).
    // Файл передається звичайним multipart-запитом, а повідомлення розсилається через IHubContext.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ChatFileStorage.MaxFileSize + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = ChatFileStorage.MaxFileSize + 1024 * 1024)]
    public async Task<IActionResult> Upload(int projectId, IFormFile? file, string? text, string? recipientId)
    {
        var me = await _chat.GetMemberAsync(projectId, CurrentUserId);
        if (me is null) return StatusCode(StatusCodes.Status403Forbidden, new { error = "Чат доступний лише учасникам цього проєкту." });

        var error = ChatFileStorage.Validate(file);
        text = text?.Trim();
        if (text?.Length > ChatMessage.MaxTextLength)
            error ??= $"Повідомлення задовге (максимум {ChatMessage.MaxTextLength} символів).";

        ChatMemberDto? recipient = null;
        if (!string.IsNullOrEmpty(recipientId))
        {
            recipient = await _chat.GetMemberAsync(projectId, recipientId);
            if (recipient is null) error ??= "Отримувач не є учасником цього проєкту.";
            else if (recipient.UserId == me.UserId) error ??= "Не можна надіслати приватне повідомлення самому собі.";
        }

        if (error is not null) return BadRequest(new { error });

        var stored = await _files.SaveAsync(projectId, file!, HttpContext.RequestAborted);
        var message = await _chat.SaveAsync(new ChatMessage
        {
            ProjectId = projectId,
            SenderId = me.UserId,
            SenderName = me.Name,
            RecipientId = recipient?.UserId,
            RecipientName = recipient?.Name,
            Text = string.IsNullOrEmpty(text) ? null : text,
            SentAt = DateTime.UtcNow,
            AttachmentName = stored.OriginalName,
            AttachmentStoredName = stored.StoredName,
            AttachmentContentType = stored.ContentType,
            AttachmentSize = stored.Size
        });

        await _notifier.BroadcastAsync(message);
        return Ok(new { ok = true, id = message.Id });
    }

    // GET: /Chat/Attachment/5 — видача вкладення лише тим, хто може бачити повідомлення.
    public async Task<IActionResult> Attachment(int id, bool download = false)
    {
        var message = await _chat.FindVisibleMessageAsync(id, CurrentUserId);
        if (message is null || !message.HasAttachment) return NotFound();
        if (!await _chat.IsMemberAsync(message.ProjectId, CurrentUserId)) return Forbid();

        var path = _files.GetPath(message.ProjectId, message.AttachmentStoredName!);
        if (path is null) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        var contentType = message.AttachmentContentType ?? "application/octet-stream";

        // Зображення показуються у вікні чату, інші файли — завантажуються.
        return message.IsImage && !download
            ? PhysicalFile(path, contentType)
            : PhysicalFile(path, contentType, message.AttachmentName ?? "file");
    }
}
