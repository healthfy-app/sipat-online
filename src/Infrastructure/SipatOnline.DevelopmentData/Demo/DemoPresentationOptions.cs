namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The demonstration for the local Docker (docker-local.ps1): ten companies with the three programs of the public page.</summary>
public sealed class DemoPresentationOptions
{
    public const string SectionName = "SipatOnline:DemoPresentation";

    public bool Enabled { get; set; }

    /// <summary>The size of the one video every course plays, which whoever turns the demonstration on puts in the storage.</summary>
    public long VideoSizeBytes { get; set; }

    public bool IsValid => !Enabled || VideoSizeBytes > 0;
}
