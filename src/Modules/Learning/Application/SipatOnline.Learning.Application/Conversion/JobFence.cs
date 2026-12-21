namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// What must still hold for a job when it is written: still this instance's (<see cref="Owned"/>), or still left
/// "Running" by a worker whose lease expired before <see cref="LeaseExpiredBefore"/> (<see cref="Abandoned"/>).
/// </summary>
public sealed record JobFence(DateTimeOffset? LeaseExpiredBefore)
{
    public static JobFence Owned { get; } = new((DateTimeOffset?)null);

    public static JobFence Abandoned(DateTimeOffset now) => new(now);
}
