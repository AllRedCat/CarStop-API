using CarStop.Domain.Enums;

namespace CarStop.Application.Common.Interfaces;

public sealed record MailDiagnosticsResult(
    bool ConfigOk,
    bool ConnectionOk,
    bool SendResult,
    string Message,
    DateTime Timestamp);

public interface IEmailService
{
    Task SendEmailAsync(
        string toEmail,
        string subject,
        string htmlBody,
        string? plainTextBody = null,
        CancellationToken cancellationToken = default);

    Task SendPartnerApprovalEmailAsync(
        string toEmail,
        string recipientName,
        string parkingLotName,
        string temporaryPassword,
        CancellationToken cancellationToken = default);

    Task SendPasswordResetEmailAsync(
        string toEmail,
        string recipientName,
        string resetTokenOrUrl,
        CancellationToken cancellationToken = default);

    Task<MailDiagnosticsResult> CheckDiagnosticsAsync(CancellationToken cancellationToken = default);
}

public sealed record StoredImageResult(
    string Uuid,
    string Hash,
    string Mimetype,
    long SizeBytes,
    string StoragePath);

public sealed record StoredImageStream(
    string Uuid,
    string Mimetype,
    Stream Content);

public interface IImageStorageService
{
    Task<StoredImageResult> StoreAsync(
        Stream content,
        string mimetype,
        int? createdBy = null,
        CancellationToken cancellationToken = default);

    Task<StoredImageStream?> OpenReadAsync(
        string uuid,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string uuid,
        CancellationToken cancellationToken = default);
}

public interface IParkingAvailabilityCache
{
    Task<int?> GetFreeLotsAsync(int parkingLotId, CancellationToken cancellationToken = default);
    Task SetFreeLotsAsync(int parkingLotId, int freeLots, TimeSpan? ttl = null, CancellationToken cancellationToken = default);
    Task InvalidateParkingLotAsync(int parkingLotId, CancellationToken cancellationToken = default);
    Task InvalidatePublicDiscoveryAsync(CancellationToken cancellationToken = default);
    Task InvalidateMunicipalDiscoveryAsync(CancellationToken cancellationToken = default);
}

public sealed record PaymentNotificationEvent(
    int PaymentId,
    string? AsaasId,
    int ParkingLotId,
    int? AppUserId,
    string? Plate,
    PaymentStatus Status,
    PaymentBillingType BillingType,
    decimal TotalValue,
    DateTime? ExitDeadline,
    DateTime OccurredAtUtc);

public interface IPaymentNotificationHub
{
    Task NotifyPaymentStatusChangedAsync(
        PaymentNotificationEvent notification,
        CancellationToken cancellationToken = default);
}
