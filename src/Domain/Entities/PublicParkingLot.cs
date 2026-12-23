using CarStop.Domain.Common;
using CarStop.Domain.ValueObjects;

namespace CarStop.Domain.Entities;

public class PublicParkingLot : Entity<int>
{
    public int TransportDepartmentId { get; set; }
    public TransportDepartment? TransportDepartment { get; set; }
    public string Address { get; set; } = string.Empty;
    public string Number { get; set; } = string.Empty;
    public string Cep { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public bool Status { get; set; } = true;
    public OperationalSchedule? OperationalSchedule { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsOpenAt(DateTime localDateTime)
    {
        if (!Status)
        {
            return false;
        }

        var schedule = OperationalSchedule ?? TransportDepartment?.OperationalSchedule;
        return schedule is null || schedule.IsOpenAt(localDateTime);
    }
}
