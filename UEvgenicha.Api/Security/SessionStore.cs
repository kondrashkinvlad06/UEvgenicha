using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace UEvgenicha.Api.Security;

// Учебные сессии хранятся в памяти сервера, а не в БД.
public sealed class SessionStore
{
    private readonly ConcurrentDictionary<string, Session> _sessions = new();
    public sealed record Session(long UserId, DateTimeOffset ExpiresAt);
    private static string Key(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public string Create(long userId)
    {
        foreach (var pair in _sessions)
            if (pair.Value.ExpiresAt <= DateTimeOffset.UtcNow)
                _sessions.TryRemove(pair.Key, out _);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _sessions[Key(token)] = new Session(userId, DateTimeOffset.UtcNow.AddHours(2));
        return token;
    }

    public Session? Find(string token)
    {
        if (token.Length != 64 || !_sessions.TryGetValue(Key(token), out var session)) return null;
        if (session.ExpiresAt > DateTimeOffset.UtcNow) return session;
        Remove(token);
        return null;
    }

    public void Remove(string token) => _sessions.TryRemove(Key(token), out _);
}
