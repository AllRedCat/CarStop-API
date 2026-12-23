using System.Collections.Concurrent;
using System.Security.Cryptography;
using CarStop.Application.Common.Interfaces;
using CarStop.Domain.Common;
using Microsoft.Extensions.Logging;

namespace CarStop.Infrastructure.Common;

public sealed class LoggingEmailService : IEmailService
{
    private readonly ILogger<LoggingEmailService> _logger;
    private readonly IDateTimeProvider _dateTimeProvider;

    public LoggingEmailService(ILogger<LoggingEmailService> logger, IDateTimeProvider dateTimeProvider)
    {
        _logger = logger;
        _dateTimeProvider = dateTimeProvider;
    }

    public Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string? plainTextBody = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[DevStub Email] To={ToEmail}, Subject={Subject}", toEmail, subject);
        return Task.CompletedTask;
    }

    public Task SendPartnerApprovalEmailAsync(
        string toEmail,
        string recipientName,
        string parkingLotName,
        string temporaryPassword,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DevStub PartnerApprovalEmail] To={ToEmail}, Recipient={RecipientName}, Lot={ParkingLotName}",
            toEmail,
            recipientName,
            parkingLotName);
        return Task.CompletedTask;
    }

    public Task SendPasswordResetEmailAsync(
        string toEmail,
        string recipientName,
        string resetTokenOrUrl,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DevStub PasswordResetEmail] To={ToEmail}, Recipient={RecipientName}",
            toEmail,
            recipientName);
        return Task.CompletedTask;
    }

    public Task<MailDiagnosticsResult> CheckDiagnosticsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(new MailDiagnosticsResult(
            ConfigOk: true,
            ConnectionOk: true,
            SendResult: true,
            Message: "In-memory development email stub is active.",
            Timestamp: _dateTimeProvider.UtcNow));
}

public sealed class InMemoryImageStorageService : IImageStorageService
{
    private readonly ConcurrentDictionary<string, (string Mimetype, byte[] Bytes)> _store = new(StringComparer.OrdinalIgnoreCase);

    public async Task<StoredImageResult> StoreAsync(
        Stream content,
        string mimetype,
        int? createdBy = null,
        CancellationToken cancellationToken = default)
    {
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, cancellationToken);
        var bytes = ms.ToArray();
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var uuid = Guid.NewGuid().ToString();
        var safeMime = string.IsNullOrWhiteSpace(mimetype) ? "application/octet-stream" : mimetype;

        _store[uuid] = (safeMime, bytes);
        return new StoredImageResult(uuid, hash, safeMime, bytes.LongLength, $"memory://{uuid}");
    }

    public Task<StoredImageStream?> OpenReadAsync(string uuid, CancellationToken cancellationToken = default)
    {
        if (_store.TryGetValue(uuid, out var item))
        {
            return Task.FromResult<StoredImageStream?>(
                new StoredImageStream(uuid, item.Mimetype, new MemoryStream(item.Bytes, writable: false)));
        }

        return Task.FromResult<StoredImageStream?>(null);
    }

    public Task<bool> DeleteAsync(string uuid, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.TryRemove(uuid, out _));
}

public sealed class CacheBackedParkingAvailabilityCache : IParkingAvailabilityCache
{
    private static readonly TimeSpan DefaultFreeLotsTtl = TimeSpan.FromMinutes(2);
    private readonly ICacheService _cacheService;

    public CacheBackedParkingAvailabilityCache(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }

    public Task<int?> GetFreeLotsAsync(int parkingLotId, CancellationToken cancellationToken = default) =>
        _cacheService.GetAsync<int?>(RedisKeyNamespaces.PrivateLotFreeLots(parkingLotId), cancellationToken);

    public Task SetFreeLotsAsync(
        int parkingLotId,
        int freeLots,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default) =>
        _cacheService.SetAsync(
            RedisKeyNamespaces.PrivateLotFreeLots(parkingLotId),
            freeLots,
            ttl ?? DefaultFreeLotsTtl,
            cancellationToken);

    public async Task InvalidateParkingLotAsync(int parkingLotId, CancellationToken cancellationToken = default)
    {
        await _cacheService.RemoveAsync(RedisKeyNamespaces.PrivateLotFreeLots(parkingLotId), cancellationToken);
        await _cacheService.RemoveAsync(RedisKeyNamespaces.PublicPrivateLotsDiscovery, cancellationToken);
    }

    public Task InvalidatePublicDiscoveryAsync(CancellationToken cancellationToken = default) =>
        _cacheService.RemoveAsync(RedisKeyNamespaces.PublicPrivateLotsDiscovery, cancellationToken);

    public Task InvalidateMunicipalDiscoveryAsync(CancellationToken cancellationToken = default) =>
        _cacheService.RemoveAsync(RedisKeyNamespaces.ActiveMunicipalLotsDiscovery, cancellationToken);
}

public sealed class LoggingPaymentNotificationHub : IPaymentNotificationHub
{
    private readonly ILogger<LoggingPaymentNotificationHub> _logger;

    public LoggingPaymentNotificationHub(ILogger<LoggingPaymentNotificationHub> logger)
    {
        _logger = logger;
    }

    public Task NotifyPaymentStatusChangedAsync(
        PaymentNotificationEvent notification,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DevStub PaymentNotificationHub] PaymentId={PaymentId}, Status={Status}, LotId={ParkingLotId}",
            notification.PaymentId,
            notification.Status,
            notification.ParkingLotId);
        return Task.CompletedTask;
    }
}
