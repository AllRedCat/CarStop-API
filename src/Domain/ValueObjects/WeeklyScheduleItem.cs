namespace CarStop.Domain.ValueObjects;

public sealed record WeeklyScheduleItem
{
    public string Day { get; init; } = string.Empty;
    public bool IsOpen { get; init; }
    public string? StartTime { get; init; }
    public string? EndTime { get; init; }

    public WeeklyScheduleItem()
    {
    }

    public WeeklyScheduleItem(string day, bool isOpen, string? startTime, string? endTime)
    {
        Day = day?.Trim() ?? string.Empty;
        IsOpen = isOpen;
        StartTime = startTime?.Trim();
        EndTime = endTime?.Trim();
    }
}
