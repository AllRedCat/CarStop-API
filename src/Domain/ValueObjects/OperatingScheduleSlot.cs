using System.Globalization;
using CarStop.Domain.Common;

namespace CarStop.Domain.ValueObjects;

public sealed record OperatingScheduleSlot
{
    public int Day { get; init; }
    public string Open { get; init; } = "00:00";
    public string Close { get; init; } = "23:59";

    public OperatingScheduleSlot()
    {
    }

    public OperatingScheduleSlot(int day, string open, string close)
    {
        if (day is < 0 or > 6)
        {
            throw new DomainValidationException("Dia do horário de funcionamento deve estar entre 0 (Domingo) e 6 (Sábado).");
        }

        if (string.IsNullOrWhiteSpace(open) || string.IsNullOrWhiteSpace(close))
        {
            throw new DomainValidationException("Horários de abertura e fechamento são obrigatórios.");
        }

        Day = day;
        Open = open.Trim();
        Close = close.Trim();
    }

    public bool IsOpenAt(DateTime localDateTime)
    {
        var currentDay = (int)localDateTime.DayOfWeek;
        if (Day != currentDay)
        {
            return false;
        }

        if (!TryParseTime(Open, out var openTime) || !TryParseTime(Close, out var closeTime))
        {
            return false;
        }

        var nowTime = TimeOnly.FromDateTime(localDateTime);
        if (closeTime >= openTime)
        {
            return nowTime >= openTime && nowTime <= closeTime;
        }

        // Overnight slot (e.g., 22:00 -> 06:00)
        return nowTime >= openTime || nowTime <= closeTime;
    }

    private static bool TryParseTime(string raw, out TimeOnly time) =>
        TimeOnly.TryParseExact(
            raw.Trim(),
            ["HH:mm", "H:mm", "HH:mm:ss"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time);
}
