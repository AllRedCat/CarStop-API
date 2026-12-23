using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class Voucher : Entity<int>
{
    public int CampaignId { get; set; }
    public Campaign? Campaign { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ValidityDays { get; set; }
    public int MinutesOffered { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string Code => Name;

    public ICollection<UserVoucher> UserVouchers { get; set; } = new List<UserVoucher>();
}
