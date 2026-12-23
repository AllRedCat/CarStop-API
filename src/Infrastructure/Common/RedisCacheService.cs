using System.Collections.Concurrent;
using System.Text.Json;
using CarStop.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace CarStop.Infrastructure.Common;

public sealed class RedisCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly IConnectionMultiplexer? _multiplexer;
    private readonly ILogger<RedisCacheService> _logger;

    private readonly ConcurrentDictionary<string, (string Value, DateTime? ExpiresAtUtc)> _fallbackStrings = new();
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> _fallbackSets = new();

    public RedisCacheService(
        ILogger<RedisCacheService> logger,
        IConnectionMultiplexer? multiplexer = null)
    {
        _logger = logger;
        _multiplexer = multiplexer;
    }

    private IDatabase? TryGetDatabase()
    {
        if (_multiplexer is { IsConnected: true })
        {
            return _multiplexer.GetDatabase();
        }

        return null;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var raw = await GetStringAsync(key, cancellationToken);
        if (string.IsNullOrEmpty(raw))
        {
            return default;
        }

        return JsonSerializer.Deserialize<T>(raw, JsonOptions);
    }

    public async Task<string?> GetStringAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                var value = await db.StringGetAsync(key);
                return value.HasValue ? value.ToString() : null;
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis StringGet failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        return TryGetFallbackEntry(key, out var entry) ? entry.Value : null;
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken cancellationToken = default)
    {
        var serialized = JsonSerializer.Serialize(value, JsonOptions);
        return SetStringAsync(key, serialized, ttl, cancellationToken);
    }

    public async Task SetStringAsync(string key, string value, TimeSpan? ttl = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                await db.StringSetAsync(key, value, ttl);
                return;
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis StringSet failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        var expiresAt = ttl.HasValue ? DateTime.UtcNow.Add(ttl.Value) : (DateTime?)null;
        _fallbackStrings[key] = (value, expiresAt);
    }

    public async Task<bool> SetIfNotExistsAsync(string key, string value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                return await db.StringSetAsync(key, value, ttl, When.NotExists);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis SetIfNotExists failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        var now = DateTime.UtcNow;
        var expiresAt = now.Add(ttl);
        while (true)
        {
            if (TryGetFallbackEntry(key, out _))
            {
                return false;
            }

            if (_fallbackStrings.TryAdd(key, (value, expiresAt)))
            {
                return true;
            }
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                return await db.KeyExistsAsync(key);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis KeyExists failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        return TryGetFallbackEntry(key, out _);
    }

    public async Task<TimeSpan?> GetTimeToLiveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                return await db.KeyTimeToLiveAsync(key);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis KeyTimeToLive failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        if (TryGetFallbackEntry(key, out var entry) && entry.ExpiresAtUtc.HasValue)
        {
            var remaining = entry.ExpiresAtUtc.Value - DateTime.UtcNow;
            return remaining > TimeSpan.Zero ? remaining : null;
        }

        return null;
    }

    public async Task<bool> RefreshTtlAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                return await db.KeyExpireAsync(key, ttl);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis KeyExpire failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        if (TryGetFallbackEntry(key, out var entry))
        {
            _fallbackStrings[key] = (entry.Value, DateTime.UtcNow.Add(ttl));
            return true;
        }

        return false;
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                await db.KeyDeleteAsync(key);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis KeyDelete failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        _fallbackStrings.TryRemove(key, out _);
        _fallbackSets.TryRemove(key, out _);
    }

    public async Task SetAddAsync(string key, string member, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                await db.SetAddAsync(key, member);
                return;
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis SetAdd failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        var set = _fallbackSets.GetOrAdd(key, _ => new ConcurrentDictionary<string, byte>(StringComparer.Ordinal));
        set[member] = 0;
    }

    public async Task SetRemoveAsync(string key, string member, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                await db.SetRemoveAsync(key, member);
                return;
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis SetRemove failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        if (_fallbackSets.TryGetValue(key, out var set))
        {
            set.TryRemove(member, out _);
        }
    }

    public async Task<IReadOnlyCollection<string>> SetMembersAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = TryGetDatabase();
        if (db is not null)
        {
            try
            {
                var members = await db.SetMembersAsync(key);
                return members.Where(m => m.HasValue).Select(m => m.ToString()).ToArray();
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Redis SetMembers failed for key {Key}; falling back to in-memory cache.", key);
            }
        }

        if (_fallbackSets.TryGetValue(key, out var set))
        {
            return set.Keys.ToArray();
        }

        return Array.Empty<string>();
    }

    private bool TryGetFallbackEntry(string key, out (string Value, DateTime? ExpiresAtUtc) entry)
    {
        if (_fallbackStrings.TryGetValue(key, out entry))
        {
            if (!entry.ExpiresAtUtc.HasValue || entry.ExpiresAtUtc.Value > DateTime.UtcNow)
            {
                return true;
            }

            _fallbackStrings.TryRemove(key, out _);
        }

        entry = default;
        return false;
    }
}
