using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Draws;

/// <summary>What a draw and its prizes are called: each name on one line, with no space left over.</summary>
public static class DrawNames
{
    public const int MaximumLength = 80, MaximumPrizeLength = 80;

    private static readonly char[] Separators = [' ', '\t', '\r', '\n'];

    /// <summary>The name of a draw as typed; empty when none was given.</summary>
    public static Result<string> Read(string? typed)
    {
        var name = OnOneLine(typed);
        return name.Length > MaximumLength ? PrizeDrawErrors.NameInvalid : Result<string>.Success(name);
    }

    /// <summary>The names of the prizes as typed; none when no prize was named, and all of them once one was.</summary>
    public static Result<IReadOnlyList<string>> ReadPrizes(IReadOnlyList<string>? typed)
    {
        if (typed is null || typed.All(string.IsNullOrWhiteSpace)) return Result<IReadOnlyList<string>>.Success([]);
        var names = typed.Select(OnOneLine).ToArray();
        return names.Any(name => name.Length is 0 or > MaximumPrizeLength) ? PrizeDrawErrors.PrizeNameInvalid : Result<IReadOnlyList<string>>.Success(names);
    }

    private static string OnOneLine(string? typed) => string.Join(' ', (typed ?? string.Empty).Split(Separators, StringSplitOptions.RemoveEmptyEntries));
}
