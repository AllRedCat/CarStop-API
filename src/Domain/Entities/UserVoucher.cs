using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class UserVoucher : Entity<int>
{
    public const string StatusActive = "active";
    public const string StatusUsed = "used";
    public const string StatusExpired = "expired";

    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public int CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public int? VoucherId { get; set; }
    public Voucher? Voucher { get; set; }

    public string Status { get; set; } = StatusActive;
    public DateTime? RedeemedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public int MinutesGranted { get; set; }
    public int MinutesUsed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int RemainingMinutes => Math.Max(0, MinutesGranted - MinutesUsed);

    public int DeductMinutes(int requestedMinutes, DateTime utcNow)
    {
        if (requestedMinutes <= 0)
        {
            throw new DomainValidationException("A quantidade de minutos para uso do voucher deve ser maior que zero.");
        }

        if (utcNow > ExpiresAt || string.Equals(Status, StatusExpired, StringComparison.OrdinalIgnoreCase))
        {
            Status = StatusExpired;
            throw new DomainValidationException("Este voucher está expirado.");
        }

        if (RemainingMinutes <= 0 || string.Equals(Status, StatusUsed, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainValidationException("Este voucher não possui minutos disponíveis.");
        }

        var appliedMinutes = Math.Min(requestedMinutes, RemainingMinutes);
        MinutesUsed += appliedMinutes;
        if (MinutesUsed >= MinutesGranted)
        {
            Status = StatusUsed;
        }

        return appliedMinutes;
    }
}
