using ISPSN.Application.Abstractions;

namespace ISPSN.Infrastructure.Time;

public class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
