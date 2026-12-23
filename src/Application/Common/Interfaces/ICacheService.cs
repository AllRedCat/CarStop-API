namespace CarStop.Application.Common.Interfaces;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task<string?> GetStringAsync(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken cancellationToken = default);
    Task SetStringAsync(string key, string value, TimeSpan? ttl = null, CancellationToken cancellationToken = default);
    Task<bool> SetIfNotExistsAsync(string key, string value, TimeSpan ttl, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);
    Task<TimeSpan?> GetTimeToLiveAsync(string key, CancellationToken cancellationToken = default);
    Task<bool> RefreshTtlAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    Task SetAddAsync(string key, string member, CancellationToken cancellationToken = default);
    Task SetRemoveAsync(string key, string member, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<string>> SetMembersAsync(string key, CancellationToken cancellationToken = default);
}

public static class RedisKeyNamespaces
{
    public static string BackofficeBlacklist(string jti) => $"auth:backoffice:blacklist:{jti}";
    public const string PublicPrivateLotsDiscovery = "cache:lots:public";
    public static string PrivateLotFreeLots(int parkingLotId) => $"cache:lots:{parkingLotId}:free";
    public const string ActiveMunicipalLotsDiscovery = "cache:public-lots:active";
    public static string AppPasswordResetToken(string token) => $"auth:app:reset:{token}";
    public static string AppUserBlacklist(string jti) => $"auth:app:blacklist:{jti}";
    public static string AsaasWebhookIdempotency(string eventId) => $"webhook:asaas:{eventId}";
    public static string JourneyHeartbeat(int journeyId) => $"tracking:journey:{journeyId}:heartbeat";
    public static string LotActiveJourneys(int parkingLotId) => $"tracking:lot:{parkingLotId}:active";
    public static string DashboardMetric(int? lotId, string metric, string filterHash) =>
        $"cache:dashboard:{lotId?.ToString() ?? "all"}:{metric}:{filterHash}";
}
