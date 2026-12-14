namespace ProjectManager.ProjectsService.Clients;

/// <summary>
/// Типізований HTTP-клієнт до сервісу призначень: після видалення проєкту
/// сервіс призначень видаляє команду цього проєкту.
/// </summary>
public class AssignmentsClient(HttpClient http, ILogger<AssignmentsClient> logger)
{
    public async Task RemoveProjectAssignmentsAsync(int projectId, CancellationToken ct = default)
    {
        try
        {
            var response = await http.DeleteAsync($"internal/projects/{projectId}/assignments", ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Не вдалося видалити призначення проєкту {ProjectId} у сервісі призначень", projectId);
        }
    }
}
