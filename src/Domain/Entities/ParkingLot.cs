using CarStop.Domain.Common;
using CarStop.Domain.Enums;
using CarStop.Domain.ValueObjects;

namespace CarStop.Domain.Entities;

public class ParkingLot : Entity<int>
{
    public string Name { get; set; } = string.Empty;
    public string? Cnpj { get; set; }
    public int? OwnerId { get; set; }
    public User? Owner { get; set; }
    public string? Image { get; set; }
    public string? Email { get; set; }
    public string? Telephone { get; set; }

    public int TotalLots { get; set; }
    public int? CoveredLots { get; set; }
    public int? UncoveredLots { get; set; }

    public decimal? FirstHourPrice { get; set; }
    public decimal? AdditionalHourPrice { get; set; }
    public decimal? PriceWeek { get; set; }
    public decimal? PriceMonth { get; set; }

    public bool HasGracePeriod { get; set; }
    public int? GracePeriodMinutes { get; set; }

    public string Cep { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string Neighborhood { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }

    public List<OperatingScheduleSlot> OperatingSchedule { get; set; } = [];

    public bool HasDoorman { get; set; }
    public bool HasParkingBarrier { get; set; }
    public bool HasCamera { get; set; }
    public bool HasCameraPayment { get; set; }
    public bool AcceptsVouchers { get; set; }
    public bool HasVallet { get; set; }
    public bool HasWash { get; set; }
    public bool HasAccessibility { get; set; }
    public bool HasTransfer { get; set; }
    public bool HasSecurity { get; set; }

    public ParkingLotStatus Status { get; set; } = ParkingLotStatus.Default;
    public ParkingLotTier Tier { get; set; } = ParkingLotTier.Info;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ParkingLotOperator> Operators { get; set; } = new List<ParkingLotOperator>();
    public ICollection<RecordParking> Records { get; set; } = new List<RecordParking>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    public ICollection<Journey> Journeys { get; set; } = new List<Journey>();

    public int ComputeFreeLots(int activeOccupiedCount) =>
        Math.Max(0, TotalLots - Math.Max(0, activeOccupiedCount));

    public bool IsOpenAt(DateTime localDateTime) =>
        Status == ParkingLotStatus.Default &&
        OperatingSchedule.Any(slot => slot.IsOpenAt(localDateTime));

    public bool IsWithinGracePeriod(DateTime entryTimeUtc, DateTime referenceTimeUtc)
    {
        if (!HasGracePeriod || !GracePeriodMinutes.HasValue || GracePeriodMinutes.Value <= 0)
        {
            return false;
        }

        return (referenceTimeUtc - entryTimeUtc).TotalMinutes <= GracePeriodMinutes.Value;
    }

    public void SoftDelete()
    {
        Status = ParkingLotStatus.Deleted;
    }
}
