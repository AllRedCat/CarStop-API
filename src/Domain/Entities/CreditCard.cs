using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class CreditCard : Entity<int>
{
    public int AppUserId { get; set; }
    public AppUser? AppUser { get; set; }
    public string CreditCardBrand { get; set; } = string.Empty;
    public string CardNickname { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public string AsaasCreditCardToken { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
