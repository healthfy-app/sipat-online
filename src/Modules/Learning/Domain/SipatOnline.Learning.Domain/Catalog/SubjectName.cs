namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The name of an assunto.</summary>
public static class SubjectName
{
    public const int MaximumLength = 200;

    /// <summary>The name as it is kept: its words, with one space between them. Empty when there is none.</summary>
    public static string Of(string? name) => string.Join(' ', (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
