using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class Vehicle : Entity<int>
{
    public int AppUserId { get; set; }
    public AppUser? AppUser { get; set; }
    public string VehiclePlate { get; set; } = string.Empty;
    public string Branding { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string? Image { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public static string NormalizePlate(string plate) =>
        string.IsNullOrWhiteSpace(plate)
            ? throw new DomainValidationException("Placa do veículo é obrigatória.")
            : plate.Trim().Replace("-", string.Empty).ToUpperInvariant();
}
