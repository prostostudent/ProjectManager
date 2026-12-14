namespace ProjectManager.Web.Services;

/// <summary>
/// ЛР4: хто зараз «онлайн» у чатах проєктів. Зберігає відповідність
/// підключення SignalR (ConnectionId) → проєкти, до яких воно приєдналося, і користувача.
/// Реєструється як Singleton, тому доступ синхронізовано через lock.
/// </summary>
public class ChatPresenceTracker
{
    private readonly object _sync = new();

    // ConnectionId → (ProjectId → користувач)
    private readonly Dictionary<string, Dictionary<int, ChatPresenceEntry>> _connections = new();

    public IReadOnlyCollection<string> Join(int projectId, string connectionId, string userId, string userName)
    {
        lock (_sync)
        {
            if (!_connections.TryGetValue(connectionId, out var projects))
                _connections[connectionId] = projects = new Dictionary<int, ChatPresenceEntry>();
            projects[projectId] = new ChatPresenceEntry(userId, userName);
            return OnlineUnsafe(projectId);
        }
    }

    public IReadOnlyCollection<string> Leave(int projectId, string connectionId)
    {
        lock (_sync)
        {
            if (_connections.TryGetValue(connectionId, out var projects))
            {
                projects.Remove(projectId);
                if (projects.Count == 0) _connections.Remove(connectionId);
            }
            return OnlineUnsafe(projectId);
        }
    }

    /// <summary>Підключення закрито: прибрати його з усіх проєктів. Повертає змінені списки «онлайн».</summary>
    public IReadOnlyList<(int ProjectId, IReadOnlyCollection<string> Online)> Disconnect(string connectionId)
    {
        lock (_sync)
        {
            if (!_connections.Remove(connectionId, out var projects)) return [];
            return projects.Keys
                .Select(p => (ProjectId: p, Online: (IReadOnlyCollection<string>)OnlineUnsafe(p)))
                .ToList();
        }
    }

    /// <summary>Дані користувача, якщо підключення приєдналося до чату проєкту; інакше null.</summary>
    public ChatPresenceEntry? Find(int projectId, string connectionId)
    {
        lock (_sync)
        {
            return _connections.TryGetValue(connectionId, out var projects) &&
                   projects.TryGetValue(projectId, out var entry)
                ? entry
                : null;
        }
    }

    public IReadOnlyCollection<string> Online(int projectId)
    {
        lock (_sync) return OnlineUnsafe(projectId);
    }

    /// <summary>Усі (проєкт, підключення) користувача — для відкликання доступу.</summary>
    public IReadOnlyList<(int ProjectId, string ConnectionId)> ConnectionsOf(string userId)
    {
        lock (_sync)
        {
            return _connections
                .SelectMany(c => c.Value
                    .Where(p => p.Value.UserId == userId)
                    .Select(p => (p.Key, c.Key)))
                .ToList();
        }
    }

    private string[] OnlineUnsafe(int projectId) =>
        _connections.Values
            .Where(p => p.ContainsKey(projectId))
            .Select(p => p[projectId].UserId)
            .Distinct()
            .ToArray();
}

public record ChatPresenceEntry(string UserId, string UserName);
