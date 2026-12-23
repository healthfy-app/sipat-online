namespace SipatOnline.Infrastructure.Retention;

/// <summary>When what is past its time is looked for. Section <c>Retention</c> of the settings.</summary>
public sealed class RetentionOptions
{
    public const string SectionName = "Retention";

    /// <summary>From one round to the next.</summary>
    public TimeSpan Every { get; set; } = TimeSpan.FromHours(24);

    /// <summary>After a round that failed: the database out of reach, or not migrated yet while the API starts.</summary>
    public TimeSpan RetryAfter { get; set; } = TimeSpan.FromMinutes(10);

    public bool IsValid => Every > TimeSpan.Zero && RetryAfter > TimeSpan.Zero;
}
