namespace SipatOnline.DevelopmentData;

/// <summary>The participant of the learning sample; its password is also the one of the people of the demonstration. All of it is given, or none.</summary>
public sealed class SampleParticipantOptions
{
    public const string SectionName = "SipatOnline:Learning:DevelopmentSampleParticipant";

    public string? LoginIdentifier { get; set; }

    public string? DisplayName { get; set; }

    public string? Password { get; set; }

    public bool IsLeftOut => string.IsNullOrWhiteSpace(LoginIdentifier) && string.IsNullOrWhiteSpace(DisplayName) && string.IsNullOrEmpty(Password);

    public bool IsComplete => !string.IsNullOrWhiteSpace(LoginIdentifier) && !string.IsNullOrWhiteSpace(DisplayName) && !string.IsNullOrEmpty(Password);
}
