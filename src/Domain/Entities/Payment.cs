using CarStop.Domain.Common;
using CarStop.Domain.Enums;

namespace CarStop.Domain.Entities;

public class Payment : Entity<int>
{
    public string? AsaasId { get; set; }
    public int? AppUserId { get; set; }
    public AppUser? AppUser { get; set; }
    public int ParkingLotId { get; set; }
    public ParkingLot? ParkingLot { get; set; }
    public int? UserVoucherId { get; set; }
    public UserVoucher? UserVoucher { get; set; }
    public int? CreditCardId { get; set; }
    public CreditCard? CreditCard { get; set; }

    public PaymentBillingType BillingType { get; set; } = PaymentBillingType.PIX;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public int Duration { get; set; }
    public decimal Value { get; set; }
    public decimal TotalValue { get; set; }
    public decimal? AsaasFee { get; set; }
    public decimal? PlatformFee { get; set; }

    public DateTime? ExitDeadline { get; set; }

    public string? Plate { get; set; }
    public string? Model { get; set; }
    public string? Color { get; set; }

    public string? PixQrCode { get; set; }
    public string? PixQrCodeImage { get; set; }
    public string? Notes { get; set; }

    public DateTime? PaidAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public void MarkPaid(DateTime paidAtUtc, DateTime? exitDeadlineUtc = null)
    {
        Status = PaymentStatus.Paid;
        PaidAt = paidAtUtc;
        if (exitDeadlineUtc.HasValue)
        {
            ExitDeadline = exitDeadlineUtc.Value;
        }
    }
}
