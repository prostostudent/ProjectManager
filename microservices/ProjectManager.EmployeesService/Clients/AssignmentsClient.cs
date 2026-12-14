namespace ProjectManager.EmployeesService.Clients;

/// <summary>
/// Типізований HTTP-клієнт до сервісу призначень (створюється через IHttpClientFactory).
/// Після видалення співробітника сервіс повідомляє сервіс призначень, щоб той прибрав його призначення.
/// </summary>
public class AssignmentsClient(HttpClient http, ILogger<AssignmentsClient> logger)
{
    public async Task RemoveEmployeeAssignmentsAsync(int employeeId, CancellationToken ct = default)
    {
        try
        {
            var response = await http.DeleteAsync($"internal/employees/{employeeId}/assignments", ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Співробітника вже видалено: недоступність сервісу призначень не скасовує операцію.
            // Сервіс призначень і так показує такі записи як «співробітника не знайдено».
            logger.LogWarning(ex, "Не вдалося видалити призначення співробітника {EmployeeId} у сервісі призначень", employeeId);
        }
    }
}
