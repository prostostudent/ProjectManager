using System.ComponentModel.DataAnnotations.Schema;

namespace ProjectManager.Web.Models;

/// <summary>
/// ЛР4: повідомлення в чаті проєкту. Загальне (бачать усі учасники проєкту) або приватне
/// (<see cref="RecipientId"/> заповнено: бачать лише відправник і отримувач). Може містити вкладення.
/// </summary>
public class ChatMessage
{
    public const int MaxTextLength = 2000;

    public int Id { get; set; }

    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    /// <summary>Відправник; null, якщо його обліковий запис видалено (ім'я зберігається в <see cref="SenderName"/>).</summary>
    public string? SenderId { get; set; }
    public ApplicationUser? Sender { get; set; }
    public string SenderName { get; set; } = string.Empty;

    /// <summary>Отримувач приватного повідомлення; null — повідомлення для всіх учасників проєкту.</summary>
    public string? RecipientId { get; set; }
    public ApplicationUser? Recipient { get; set; }
    public string? RecipientName { get; set; }

    public string? Text { get; set; }

    /// <summary>Час надсилання (UTC).</summary>
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    // ----- Вкладення (зображення або файл) -----
    /// <summary>Оригінальна назва файлу.</summary>
    public string? AttachmentName { get; set; }
    /// <summary>Назва файлу на диску (GUID + розширення) у App_Data/uploads/chat/project-{id}.</summary>
    public string? AttachmentStoredName { get; set; }
    public string? AttachmentContentType { get; set; }
    public long? AttachmentSize { get; set; }

    [NotMapped] public bool IsPrivate => RecipientId is not null;
    [NotMapped] public bool HasAttachment => AttachmentStoredName is not null;
    [NotMapped] public bool IsImage => AttachmentContentType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true;
}
