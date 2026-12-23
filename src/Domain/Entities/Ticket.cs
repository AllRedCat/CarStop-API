using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class Ticket : Entity<int>
{
    public int? ParkingLotId { get; set; }
    public ParkingLot? ParkingLot { get; set; }
    public string? LicensePlate { get; set; }
    public string? VehicleType { get; set; }
    public decimal? Value { get; set; }
    public DateTime? EntryAt { get; set; }
    public DateTime? ExitAt { get; set; }
    public DateTime? ValidityDate { get; set; }
    public string? DurationLabel { get; set; }
    public string Source { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string OriginalCode { get; set; } = string.Empty;
    public string? RawPayloadJson { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
