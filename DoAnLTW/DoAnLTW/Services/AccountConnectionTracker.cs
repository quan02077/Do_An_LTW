using System.Collections.Concurrent;

namespace DoAnLTW.Services;

/// <summary>Giữ các kết nối SignalR để thu hồi quyền ngay khi vai trò tài khoản đổi.</summary>
public sealed class AccountConnectionTracker
{
    private readonly ConcurrentDictionary<string, (int AccountId, Action Abort)> _connections = new();

    public void Register(int accountId, string connectionId, Action abort) =>
        _connections[connectionId] = (accountId, abort);

    public void Unregister(string connectionId) => _connections.TryRemove(connectionId, out _);

    public void AbortAccount(int accountId)
    {
        foreach (var connection in _connections)
            if (connection.Value.AccountId == accountId && _connections.TryRemove(connection.Key, out var active))
                active.Abort();
    }
}
