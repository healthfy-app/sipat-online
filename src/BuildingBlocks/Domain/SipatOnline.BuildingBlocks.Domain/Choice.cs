namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>
/// A word of a request that stands for one of a few choices, in capitals or not; null when it is none of them. .NET alone
/// takes any number for a choice, so a "7" would go through as one that does not exist.
/// </summary>
public static class Choice
{
    public static T? Of<T>(string? word) where T : struct, Enum =>
        Enum.TryParse<T>(word, ignoreCase: true, out var found) && Enum.IsDefined(found) ? found : null;
}
