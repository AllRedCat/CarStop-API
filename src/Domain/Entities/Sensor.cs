using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class Sensor : Entity<int>
{
    public bool Status { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public int? PublicParkingLotId { get; set; }
    public PublicParkingLot? PublicParkingLot { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public void UpdateStatus(bool status, DateTime utcNow)
    {
        Status = status;
        UpdatedAt = utcNow;
    }
}
