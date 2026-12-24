namespace SipatOnline.DevelopmentData.Demo;

/// <summary>A made-up customer of the demonstration.</summary>
public sealed record DemoCompany(string Key, string Name, string PrimaryColor)
{
    /// <summary>How the address of every company of the demonstration ends.</summary>
    public const string KeyEnding = "-demo";
}
