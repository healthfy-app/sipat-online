namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>
/// A word of a request that stands for one of a few choices, in capitals or not; null when it is none of them. .NET alone
/// takes a number for a choice, even of one that does not exist, and a list of names for another one: here a choice is its name.
/// </summary>
public static class Choice
{
    public static T? Of<T>(string? word) where T : struct, Enum
    {
        var asked = word.AsSpan().Trim();
        foreach (var name in Enum.GetNames<T>())
        {
            if (asked.Equals(name, StringComparison.OrdinalIgnoreCase)) return Enum.Parse<T>(name);
        }

        return null;
    }
}
