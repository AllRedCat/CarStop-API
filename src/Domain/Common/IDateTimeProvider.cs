namespace CarStop.Domain.Common;

public interface IDateTimeProvider
{
    DateTime UtcNow { get; }

    DateTime BrazilNow { get; }
}
