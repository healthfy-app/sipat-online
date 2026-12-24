namespace SipatOnline.Api.Hosting.Health;

/// <summary>The health check of the database, under <c>SipatOnline:Health</c>.</summary>
public sealed class DatabaseHealthOptions
{
    public const string SectionName = "SipatOnline:Health";

    /// <summary>How long the check waits for a connection before it calls the database out.</summary>
    public TimeSpan GiveUpAfter { get; set; } = TimeSpan.FromSeconds(3);
}
