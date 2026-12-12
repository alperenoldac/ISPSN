namespace ISPSN.Application.Abstractions;

/// <summary>
/// Gives the current time, so services can be tested with a fixed clock.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
