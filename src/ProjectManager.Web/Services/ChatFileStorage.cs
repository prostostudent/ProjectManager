using Microsoft.AspNetCore.StaticFiles;

namespace ProjectManager.Web.Services;

/// <summary>
/// ЛР4: зберігання вкладень чату на диску. Файли лежать поза wwwroot
/// (App_Data/uploads/chat/project-{id}), тому віддаються лише через ChatController
/// після перевірки, що користувач є учасником проєкту.
/// </summary>
public class ChatFileStorage
{
    public const long MaxFileSize = 10 * 1024 * 1024; // 10 МБ

    private static readonly HashSet<string> ImageExtensions =
        [".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp"];

    private static readonly HashSet<string> FileExtensions =
        [".pdf", ".txt", ".csv", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".odt", ".ods", ".zip", ".rar", ".7z"];

    public static string AllowedExtensionsList =>
        string.Join(", ", ImageExtensions.Concat(FileExtensions));

    public static string AcceptAttribute =>
        string.Join(",", ImageExtensions.Concat(FileExtensions));

    private readonly string _root;
    private readonly FileExtensionContentTypeProvider _contentTypes = new();

    public ChatFileStorage(IWebHostEnvironment env)
    {
        _root = Path.Combine(env.ContentRootPath, "App_Data", "uploads", "chat");
    }

    /// <summary>Перевірка файлу; повертає текст помилки або null.</summary>
    public static string? Validate(IFormFile? file)
    {
        if (file is null || file.Length == 0) return "Оберіть файл.";
        if (file.Length > MaxFileSize) return $"Файл завеликий: максимум {MaxFileSize / 1024 / 1024} МБ.";

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!ImageExtensions.Contains(ext) && !FileExtensions.Contains(ext))
            return $"Недозволений тип файлу «{ext}». Дозволено: {AllowedExtensionsList}.";
        return null;
    }

    public async Task<StoredChatFile> SaveAsync(int projectId, IFormFile file, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storedName = $"{Guid.NewGuid():N}{ext}"; // ім'я на диску не залежить від введеного користувачем
        var dir = ProjectDir(projectId);
        Directory.CreateDirectory(dir);

        await using (var stream = File.Create(Path.Combine(dir, storedName)))
            await file.CopyToAsync(stream, ct);

        // Тип вмісту визначаємо за розширенням, а не за заголовком від клієнта.
        if (!_contentTypes.TryGetContentType(storedName, out var contentType))
            contentType = "application/octet-stream";

        var originalName = Path.GetFileName(file.FileName);
        if (originalName.Length > 255) originalName = originalName[^255..];

        return new StoredChatFile(storedName, originalName, contentType, file.Length);
    }

    /// <summary>Повний шлях до файлу або null, якщо файлу немає.</summary>
    public string? GetPath(int projectId, string storedName)
    {
        // storedName генерується сервером, але додатково захищаємося від обходу каталогів.
        if (storedName != Path.GetFileName(storedName)) return null;
        var path = Path.Combine(ProjectDir(projectId), storedName);
        return File.Exists(path) ? path : null;
    }

    /// <summary>Видалення всіх вкладень проєкту (під час видалення проєкту).</summary>
    public void DeleteProjectFiles(int projectId)
    {
        var dir = ProjectDir(projectId);
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
    }

    public void Delete(int projectId, string storedName)
    {
        var path = GetPath(projectId, storedName);
        if (path is not null) File.Delete(path);
    }

    private string ProjectDir(int projectId) => Path.Combine(_root, $"project-{projectId}");
}

public record StoredChatFile(string StoredName, string OriginalName, string ContentType, long Size);
