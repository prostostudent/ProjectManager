using System.Text.Json;
using System.Text.Json.Serialization;

namespace ProjectManager.Web.Infrastructure;

/// <summary>
/// Розширення ISession для збереження складних об'єктів (серіалізація в JSON).
/// Стандартний ISession вміє зберігати лише byte[], string (SetString) та int (SetInt32).
/// </summary>
public static class SessionExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static void SetObject<T>(this ISession session, string key, T value) =>
        session.SetString(key, JsonSerializer.Serialize(value, JsonOptions));

    public static T? GetObject<T>(this ISession session, string key)
    {
        var json = session.GetString(key);
        if (string.IsNullOrEmpty(json)) return default;

        try
        {
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (JsonException)
        {
            session.Remove(key); // пошкоджені / застарілі дані
            return default;
        }
    }
}
