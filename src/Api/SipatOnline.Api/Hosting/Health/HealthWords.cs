namespace SipatOnline.Api.Hosting.Health;

/// <summary>What the health check says of what is out.</summary>
internal static class HealthWords
{
    public const string DatabaseSilent = "O banco não respondeu.";

    public const string DatabaseSlow = "O banco demorou demais para responder.";
}
