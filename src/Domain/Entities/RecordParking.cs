using CarStop.Domain.Common;
using CarStop.Domain.Enums;

namespace CarStop.Domain.Entities;

public class RecordParking : Entity<int>
{
    public string? Carplate { get; set; }
    public int ParkingLotId { get; set; }
    public ParkingLot? ParkingLot { get; set; }
    public int? AppUserId { get; set; }
    public AppUser? AppUser { get; set; }
    public int? PaymentId { get; set; }
    public Payment? Payment { get; set; }
    public DateTime EntryTime { get; set; } = DateTime.UtcNow;
    public DateTime? ExitTime { get; set; }
    public bool IsActive { get; set; } = true;
    public RecordParkingType Type { get; set; } = RecordParkingType.Private;
    public RecordParkingOrigin Origin { get; set; } = RecordParkingOrigin.App;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public void AttachCarplate(string carplate)
    {
        if (!IsActive)
        {
            throw new ConflictDomainException("Não é possível anexar placa a um registro de estacionamento finalizado.");
        }

        if (PaymentId.HasValue)
        {
            throw new ConflictDomainException("Não é possível alterar a placa após vínculo de pagamento.");
        }

        var normalized = Vehicle.NormalizePlate(carplate);
        if (normalized.Length is < 7 or > 10)
        {
            throw new DomainValidationException("Placa do veículo deve ter entre 7 e 10 caracteres.");
        }

        Carplate = normalized;
    }

    public (int TotalMinutes, decimal TotalHours) CompleteExit(DateTime exitTimeUtc, int? paymentId = null)
    {
        if (!IsActive)
        {
            throw new ConflictDomainException("Registro de estacionamento já foi finalizado.");
        }

        if (string.IsNullOrWhiteSpace(Carplate))
        {
            throw new DomainValidationException("A placa do veículo deve ser informada antes de finalizar a saída.");
        }

        if (exitTimeUtc < EntryTime)
        {
            throw new DomainValidationException("Horário de saída não pode ser anterior ao horário de entrada.");
        }

        ExitTime = exitTimeUtc;
        IsActive = false;
        if (paymentId.HasValue)
        {
            PaymentId = paymentId.Value;
        }

        var totalMinutes = (int)Math.Ceiling((exitTimeUtc - EntryTime).TotalMinutes);
        var totalHours = Math.Round((decimal)totalMinutes / 60m, 2, MidpointRounding.AwayFromZero);
        return (Math.Max(0, totalMinutes), Math.Max(0m, totalHours));
    }
}
