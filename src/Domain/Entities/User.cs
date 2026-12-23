using CarStop.Domain.Common;
using CarStop.Domain.Enums;

namespace CarStop.Domain.Entities;

public class User : Entity<int>
{
    public UserRole Role { get; set; } = UserRole.User;
    public string Name { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty;
    public string Telephone { get; set; } = string.Empty;
    public string Cep { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string Neighborhood { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? PixKey { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ParkingLot> OwnedParkingLots { get; set; } = new List<ParkingLot>();
    public ICollection<ParkingLotOperator> OperatedParkingLots { get; set; } = new List<ParkingLotOperator>();

    public IEnumerable<int> GetAccessibleParkingLotIds() =>
        OwnedParkingLots.Select(p => p.Id)
            .Concat(OperatedParkingLots.Select(op => op.ParkingLotId))
            .Distinct();
}
