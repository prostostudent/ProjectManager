using System.Net;
using ProjectManager.BuildingBlocks;

namespace ProjectManager.AssignmentsService.Clients;

// Контракти інших сервісів: лише поля, потрібні сервісу призначень (без спільних доменних класів).
public record EmployeeInfo(int Id, string FullName, string Position, bool IsActive);

public record ProjectInfo(int Id, string Name, string Status);

/// <summary>Базовий типізований клієнт: мережеві помилки й 5xx → <see cref="ServiceUnavailableException"/>.</summary>
public abstract class ServiceClientBase(HttpClient http, string serviceName)
{
    protected async Task<T?> GetOrNullAsync<T>(string url, CancellationToken ct)
    {
        var response = await SendAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return default;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    protected async Task<IReadOnlyDictionary<int, T>> GetManyAsync<T>(string resource, IEnumerable<int> ids,
        Func<T, int> key, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return new Dictionary<int, T>();

        var response = await SendAsync($"{resource}?{string.Join("&", list.Select(id => $"ids={id}"))}", ct);
        response.EnsureSuccessStatusCode();
        var items = await response.Content.ReadFromJsonAsync<List<T>>(ct) ?? [];
        return items.ToDictionary(key);
    }

    private async Task<HttpResponseMessage> SendAsync(string url, CancellationToken ct)
    {
        try
        {
            var response = await http.GetAsync(url, ct);
            if ((int)response.StatusCode >= 500) throw new ServiceUnavailableException(serviceName);
            return response;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new ServiceUnavailableException(serviceName, ex);
        }
    }
}

public static class ServiceClientExtensions
{
    /// <summary>
    /// Додаткові дані (імена) не критичні: якщо сервіс недоступний, відповідь повертається без них.
    /// </summary>
    public static async Task<IReadOnlyDictionary<int, T>> OrEmptyWhenUnavailable<T>(
        this Task<IReadOnlyDictionary<int, T>> request, ILogger logger)
    {
        try
        {
            return await request;
        }
        catch (ServiceUnavailableException ex)
        {
            logger.LogWarning("{Message} Відповідь буде без додаткових даних.", ex.Message);
            return new Dictionary<int, T>();
        }
    }
}

/// <summary>Клієнт сервісу співробітників (IHttpClientFactory, адреса з конфігурації).</summary>
public class EmployeesClient(HttpClient http) : ServiceClientBase(http, "Employees Service")
{
    public Task<EmployeeInfo?> GetAsync(int id, CancellationToken ct = default) =>
        GetOrNullAsync<EmployeeInfo>($"api/employees/{id}", ct);

    public Task<IReadOnlyDictionary<int, EmployeeInfo>> GetManyAsync(IEnumerable<int> ids, CancellationToken ct = default) =>
        GetManyAsync<EmployeeInfo>("api/employees", ids, e => e.Id, ct);
}

/// <summary>Клієнт сервісу проєктів.</summary>
public class ProjectsClient(HttpClient http) : ServiceClientBase(http, "Projects Service")
{
    public Task<ProjectInfo?> GetAsync(int id, CancellationToken ct = default) =>
        GetOrNullAsync<ProjectInfo>($"api/projects/{id}", ct);

    public Task<IReadOnlyDictionary<int, ProjectInfo>> GetManyAsync(IEnumerable<int> ids, CancellationToken ct = default) =>
        GetManyAsync<ProjectInfo>("api/projects", ids, p => p.Id, ct);
}
