using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class AppUser : Entity<int>
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? Image { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public bool IsDeleted => DeletedAt.HasValue;

    public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    public ICollection<CreditCard> CreditCards { get; set; } = new List<CreditCard>();
    public ICollection<UserVoucher> UserVouchers { get; set; } = new List<UserVoucher>();
    public ICollection<RecordParking> Records { get; set; } = new List<RecordParking>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Journey> Journeys { get; set; } = new List<Journey>();

    public void SoftDelete(DateTime utcNow)
    {
        DeletedAt ??= utcNow;
    }
}
