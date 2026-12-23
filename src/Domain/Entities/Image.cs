using CarStop.Domain.Common;

namespace CarStop.Domain.Entities;

public class Image : Entity<string>
{
    private string _uuid = string.Empty;

    public string Uuid
    {
        get => _uuid;
        set
        {
            _uuid = value;
            base.Id = value;
        }
    }

    public override string Id
    {
        get => _uuid;
        set => _uuid = value;
    }

    public string Hash { get; set; } = string.Empty;
    public string Mimetype { get; set; } = string.Empty;
    public string? StoragePath { get; set; }
    public long? SizeBytes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int? CreatedBy { get; set; }
}
