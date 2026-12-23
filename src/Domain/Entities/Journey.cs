using CarStop.Domain.Common;
using CarStop.Domain.Enums;

namespace CarStop.Domain.Entities;

public class Journey : Entity<int>
{
    public int AppUserId { get; set; }
    public AppUser? AppUser { get; set; }
    public int ParkingLotId { get; set; }
    public ParkingLot? ParkingLot { get; set; }
    public int? RecordParkingId { get; set; }
    public RecordParking? RecordParking { get; set; }
    public int? PaymentId { get; set; }
    public Payment? Payment { get; set; }

    public string? Carplate { get; set; }
    public JourneyStatus Status { get; set; } = JourneyStatus.ROUTING;

    public decimal? StartLatitude { get; set; }
    public decimal? StartLongitude { get; set; }
    public decimal? CurrentLatitude { get; set; }
    public decimal? CurrentLongitude { get; set; }
    public decimal? DestinationLatitude { get; set; }
    public decimal? DestinationLongitude { get; set; }
    public decimal? CurrentSpeed { get; set; }

    public int? DistanceMeters { get; set; }
    public int? EtaMinutes { get; set; }
    public int? GeofenceRadiusMeters { get; set; } = 100;
    public bool IsArrivedGeofence { get; set; }

    public DateTime? LastPingAt { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ArrivedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public void RecordPing(decimal latitude, decimal longitude, decimal? speed, DateTime pingAtUtc, bool enteredGeofence = false)
    {
        EnsureNotTerminal();

        CurrentLatitude = latitude;
        CurrentLongitude = longitude;
        CurrentSpeed = speed;
        LastPingAt = pingAtUtc;
        UpdatedAt = pingAtUtc;

        if (Status == JourneyStatus.SIGNAL_LOST)
        {
            Status = ArrivedAt.HasValue ? JourneyStatus.ARRIVED : JourneyStatus.ROUTING;
        }

        if (enteredGeofence)
        {
            IsArrivedGeofence = true;
            if (Status == JourneyStatus.ROUTING)
            {
                Status = JourneyStatus.ARRIVED;
                ArrivedAt ??= pingAtUtc;
            }
        }
    }

    public void MarkArrived(decimal latitude, decimal longitude, int? recordParkingId, DateTime arrivedAtUtc, bool viaGeofence = false)
    {
        EnsureNotTerminal();

        CurrentLatitude = latitude;
        CurrentLongitude = longitude;
        RecordParkingId = recordParkingId ?? RecordParkingId;
        IsArrivedGeofence |= viaGeofence;
        Status = JourneyStatus.ARRIVED;
        ArrivedAt ??= arrivedAtUtc;
        LastPingAt = arrivedAtUtc;
        UpdatedAt = arrivedAtUtc;
    }

    public void ApplyConfirmation(JourneyConfirmationAction action, int? paymentId, DateTime utcNow)
    {
        EnsureNotTerminal();

        switch (action)
        {
            case JourneyConfirmationAction.CONFIRM_PARKED:
                if (Status is not (JourneyStatus.ROUTING or JourneyStatus.ARRIVED or JourneyStatus.SIGNAL_LOST))
                {
                    throw new ConflictDomainException($"Não é possível confirmar estacionamento a partir do status {Status}.");
                }
                ArrivedAt ??= utcNow;
                Status = JourneyStatus.PARKED;
                break;

            case JourneyConfirmationAction.CONFIRM_PAYMENT:
                if (paymentId.HasValue)
                {
                    PaymentId = paymentId.Value;
                }
                Status = JourneyStatus.COMPLETED;
                CompletedAt = utcNow;
                break;

            case JourneyConfirmationAction.CANCEL:
                Status = JourneyStatus.CANCELLED;
                CompletedAt = utcNow;
                break;

            default:
                throw new DomainValidationException($"Ação de confirmação inválida: {action}.");
        }

        UpdatedAt = utcNow;
    }

    public void MarkPaymentPending(DateTime utcNow)
    {
        EnsureNotTerminal();
        Status = JourneyStatus.PAYMENT_PENDING;
        UpdatedAt = utcNow;
    }

    public void CompleteWithPayment(int paymentId, DateTime utcNow)
    {
        EnsureNotTerminal();
        PaymentId = paymentId;
        Status = JourneyStatus.COMPLETED;
        CompletedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public void Cancel(DateTime utcNow)
    {
        EnsureNotTerminal();
        Status = JourneyStatus.CANCELLED;
        CompletedAt = utcNow;
        UpdatedAt = utcNow;
    }

    public void MarkSignalLost(DateTime utcNow)
    {
        if (Status is JourneyStatus.COMPLETED or JourneyStatus.CANCELLED)
        {
            return;
        }

        Status = JourneyStatus.SIGNAL_LOST;
        UpdatedAt = utcNow;
    }

    private void EnsureNotTerminal()
    {
        if (Status is JourneyStatus.COMPLETED or JourneyStatus.CANCELLED)
        {
            throw new ConflictDomainException($"A jornada já foi encerrada com status {Status}.");
        }
    }
}
