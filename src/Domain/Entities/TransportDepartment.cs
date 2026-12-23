using CarStop.Domain.Common;
using CarStop.Domain.ValueObjects;

namespace CarStop.Domain.Entities;

public class TransportDepartment : Entity<int>
{
    public string Cnpj { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? PixKey { get; set; }
    public BankAccountInfo? BankAccount { get; set; }
    public string? ContactName { get; set; }
    public string Telephone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public OperationalSchedule? OperationalSchedule { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<PublicParkingLot> PublicParkingLots { get; set; } = new List<PublicParkingLot>();
}
