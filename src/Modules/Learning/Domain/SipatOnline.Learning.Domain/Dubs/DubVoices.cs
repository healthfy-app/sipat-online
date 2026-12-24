namespace SipatOnline.Learning.Domain.Dubs;

/// <summary>What a dub is asked in: a voice for each person who speaks, or a woman's or a man's for everybody.</summary>
public static class DubVoices
{
    public const string Each = "each";

    public const string Female = "female";

    public const string Male = "male";

    /// <summary>Where the voices of men (around 120 hertz) end and those of women (around 210) begin.</summary>
    private const double LowestFemale = 165;

    /// <summary>What a request asks for: a voice for each person, unless it wants everybody in the same.</summary>
    public static string Asked(string? voice) => voice?.Trim().ToLowerInvariant() switch
    {
        Female => Female,
        Male => Male,
        _ => Each
    };

    /// <summary>What a kept dub was asked in. Null is one from before there was a choice: a woman's for everybody.</summary>
    public static string Kept(string? voice) => voice is null ? Female : Asked(voice);

    /// <summary>The voice of one person: anything but a man's is a woman's.</summary>
    public static string OfPerson(string? voice) => Asked(voice) == Male ? Male : Female;

    /// <summary>The voice that goes with how high someone speaks, in hertz. Null, it could not be measured: a woman's, as every dub was.</summary>
    public static string OfPitch(double? pitch) => pitch < LowestFemale ? Male : Female;
}
