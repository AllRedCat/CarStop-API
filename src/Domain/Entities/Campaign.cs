using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class Campaign : Entity<int>
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Voucher> Vouchers { get; set; } = new List<Voucher>();
    public ICollection<UserVoucher> UserVouchers { get; set; } = new List<UserVoucher>();

    public bool IsCurrentlyActive(DateTime utcNow) =>
        IsActive && utcNow >= StartDate && utcNow <= EndDate;
}
