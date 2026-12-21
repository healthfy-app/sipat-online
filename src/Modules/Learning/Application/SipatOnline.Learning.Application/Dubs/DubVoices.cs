namespace SipatOnline.Learning.Application.Dubs;

/// <summary>The two voices a dub can be spoken in.</summary>
public static class DubVoices
{
    public const string Female = "female";

    public const string Male = "male";

    /// <summary>What was asked, as one of the two voices: anything but "male" is the woman's.</summary>
    public static string VoiceOf(string? asked) =>
        string.Equals(asked?.Trim(), Male, StringComparison.OrdinalIgnoreCase) ? Male : Female;
}
