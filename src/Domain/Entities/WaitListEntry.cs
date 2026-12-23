using CarStop.Domain.Common;
using CarStop.Domain.Enums;
using CarStop.Domain.ValueObjects;

namespace CarStop.Domain.Entities;

public class WaitListEntry : Entity<int>
{
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Cep { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string Neighborhood { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;

    public string ParkingLotName { get; set; } = string.Empty;
    public string ParkingLotCep { get; set; } = string.Empty;
    public string ParkingLotAddress { get; set; } = string.Empty;
    public string ParkingLotNumber { get; set; } = string.Empty;
    public string ParkingLotNeighborhood { get; set; } = string.Empty;
    public string ParkingLotState { get; set; } = string.Empty;
    public string ParkingLotCity { get; set; } = string.Empty;

    public bool HasGracePeriod { get; set; }
    public int GracePeriodMinutes { get; set; }
    public string Cnpj { get; set; } = string.Empty;
    public bool CameraPayment { get; set; }
    public UserRole Profile { get; set; } = UserRole.Client;
    public string PixKey { get; set; } = string.Empty;
    public bool TermAccept { get; set; }

    public int TotalLots { get; set; }
    public int? CoveredLots { get; set; }
    public int? UncoveredLots { get; set; }

    public bool HasDoorman { get; set; }
    public bool HasParkingBarrier { get; set; }
    public bool HasVallet { get; set; }
    public bool HasCamera { get; set; }
    public bool HasWash { get; set; }
    public bool HasTransfer { get; set; }
    public bool HasSecurity { get; set; }

    public decimal PriceFirstHour { get; set; }
    public decimal PriceOtherHours { get; set; }
    public decimal PriceWeek { get; set; }
    public decimal PriceMonth { get; set; }

    public List<OperatingScheduleSlot> OperatingSchedule { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
