namespace CarStop.Domain.Entities;

/// <summary>
/// Join entity linking backoffice operator users (<see cref="User"/>) to assigned private <see cref="ParkingLot"/> facilities.
/// </summary>
public class ParkingLotOperator
{
    public int ParkingLotId { get; set; }
    public ParkingLot? ParkingLot { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
