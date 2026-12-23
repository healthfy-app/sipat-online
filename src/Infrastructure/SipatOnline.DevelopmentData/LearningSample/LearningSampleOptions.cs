namespace SipatOnline.DevelopmentData.LearningSample;

/// <summary>Whether the first company gets the learning sample, a participant and four trainings of public videos.</summary>
public sealed class LearningSampleOptions
{
    public const string SectionName = "SipatOnline:Learning";

    public bool DevelopmentSampleEnabled { get; set; }
}
