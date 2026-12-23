using CarStop.Domain.Common;

namespace CarStop.Infrastructure.Common;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    private static readonly TimeZoneInfo BrazilTimeZone = ResolveBrazilTimeZone();

    public DateTime UtcNow => DateTime.UtcNow;

    public DateTime BrazilNow => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, BrazilTimeZone);

    private static TimeZoneInfo ResolveBrazilTimeZone()
    {
        foreach (var id in new[] { "America/Sao_Paulo", "E. South America Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("Brazil-Fallback", TimeSpan.FromHours(-3), "Brasilia", "Brasilia");
    }
}
