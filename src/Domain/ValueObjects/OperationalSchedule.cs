using System.Globalization;

namespace CarStop.Domain.ValueObjects;

public sealed class OperationalSchedule
{
    public List<WeeklyScheduleItem> WeeklySchedule { get; set; } = [];
    public List<string> Holidays { get; set; } = [];

    public OperationalSchedule()
    {
    }

    public OperationalSchedule(IEnumerable<WeeklyScheduleItem>? weeklySchedule, IEnumerable<string>? holidays)
    {
        WeeklySchedule = weeklySchedule?.ToList() ?? [];
        Holidays = holidays?.ToList() ?? [];
    }

    public bool IsOpenAt(DateTime localDateTime)
    {
        var dateIso = localDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var monthDay = localDateTime.ToString("MM-dd", CultureInfo.InvariantCulture);
        if (Holidays.Any(h =>
                string.Equals(h.Trim(), dateIso, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(h.Trim(), monthDay, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (WeeklySchedule.Count == 0)
        {
            return true;
        }

        var dayNames = GetCandidateDayNames(localDateTime.DayOfWeek);
        var item = WeeklySchedule.FirstOrDefault(w =>
            dayNames.Contains(w.Day.Trim().ToLowerInvariant()));

        if (item is null || !item.IsOpen)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(item.StartTime) || string.IsNullOrWhiteSpace(item.EndTime))
        {
            return true;
        }

        if (!TimeOnly.TryParseExact(item.StartTime.Trim(), ["HH:mm", "H:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var start) ||
            !TimeOnly.TryParseExact(item.EndTime.Trim(), ["HH:mm", "H:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
        {
            return item.IsOpen;
        }

        var now = TimeOnly.FromDateTime(localDateTime);
        return end >= start ? (now >= start && now <= end) : (now >= start || now <= end);
    }

    private static HashSet<string> GetCandidateDayNames(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Sunday => ["0", "sunday", "sun", "domingo", "dom"],
        DayOfWeek.Monday => ["1", "monday", "mon", "segunda", "segunda-feira", "seg"],
        DayOfWeek.Tuesday => ["2", "tuesday", "tue", "terca", "terça", "terca-feira", "terça-feira", "ter"],
        DayOfWeek.Wednesday => ["3", "wednesday", "wed", "quarta", "quarta-feira", "qua"],
        DayOfWeek.Thursday => ["4", "thursday", "thu", "quinta", "quinta-feira", "qui"],
        DayOfWeek.Friday => ["5", "friday", "fri", "sexta", "sexta-feira", "sex"],
        DayOfWeek.Saturday => ["6", "saturday", "sat", "sabado", "sábado", "sab"],
        _ => []
    };
}
