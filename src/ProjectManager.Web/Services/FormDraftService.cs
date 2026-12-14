using ProjectManager.Web.Infrastructure;

namespace ProjectManager.Web.Services;

/// <summary>Чернетка форми, що зберігається в сесії.</summary>
public class FormDraft<T>
{
    public T Data { get; set; } = default!;
    public DateTime SavedAt { get; set; }

    /// <summary>false — у сесії лежить оригінал, щойно отриманий з БД; true — дані змінено користувачем.</summary>
    public bool IsModified { get; set; }
}

/// <summary>Опис чернетки для списку «Незбережені чернетки».</summary>
public record DraftInfo(string Key, string Title, string Url, DateTime SavedAt, bool IsModified);

/// <summary>Сервіс тимчасового зберігання даних форм у сесії користувача (ЛР2).</summary>
public interface IFormDraftService
{
    FormDraft<T>? Get<T>(string key);
    void Save<T>(string key, T data, string title, string url, bool isModified);
    void Remove(string key);
    IReadOnlyList<DraftInfo> GetModifiedDrafts();
    void Clear();
}

/// <summary>Ключі сесії для чернеток.</summary>
public static class DraftKeys
{
    public const string EmployeeCreate = "Draft:Employee:Create";
    public static string EmployeeEdit(int id) => $"Draft:Employee:Edit:{id}";

    public const string ProjectCreate = "Draft:Project:Create";
    public static string ProjectEdit(int id) => $"Draft:Project:Edit:{id}";
}

/// <summary>
/// Реалізація на основі ASP.NET Core Session (server-side session state, дані — у IDistributedCache,
/// у браузері — лише cookie з ідентифікатором сесії).
/// Окрім самих чернеток, у сесії ведеться індекс (<see cref="IndexKey"/>), щоб показувати їх у меню.
/// </summary>
public class SessionFormDraftService : IFormDraftService
{
    private const string IndexKey = "Draft:Index";
    private readonly IHttpContextAccessor _accessor;

    public SessionFormDraftService(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    private ISession Session => _accessor.HttpContext?.Session
        ?? throw new InvalidOperationException("Сесія недоступна: перевірте, що викликано app.UseSession().");

    public FormDraft<T>? Get<T>(string key) => Session.GetObject<FormDraft<T>>(key);

    public void Save<T>(string key, T data, string title, string url, bool isModified)
    {
        var draft = new FormDraft<T> { Data = data, SavedAt = DateTime.Now, IsModified = isModified };
        Session.SetObject(key, draft);

        var index = LoadIndex();
        index.RemoveAll(d => d.Key == key);
        index.Add(new DraftInfo(key, title, url, draft.SavedAt, isModified));
        Session.SetObject(IndexKey, index);
    }

    public void Remove(string key)
    {
        Session.Remove(key);
        var index = LoadIndex();
        if (index.RemoveAll(d => d.Key == key) > 0)
            Session.SetObject(IndexKey, index);
    }

    public IReadOnlyList<DraftInfo> GetModifiedDrafts() =>
        LoadIndex().Where(d => d.IsModified).OrderByDescending(d => d.SavedAt).ToList();

    public void Clear()
    {
        foreach (var d in LoadIndex()) Session.Remove(d.Key);
        Session.Remove(IndexKey);
    }

    private List<DraftInfo> LoadIndex() => Session.GetObject<List<DraftInfo>>(IndexKey) ?? [];
}
