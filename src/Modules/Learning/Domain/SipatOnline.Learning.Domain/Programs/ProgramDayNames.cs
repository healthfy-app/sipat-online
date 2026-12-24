using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Domain.Programs;

/// <summary>What a day is called while nobody names it: its place.</summary>
public static partial class ProgramDayNames
{
    public static string Unnamed(int place) => $"Dia {place}";

    /// <summary>Whether nobody typed this name.</summary>
    public static bool IsUnnamed(string title) => ByPlace().IsMatch(title);

    [GeneratedRegex("^(Dia|Módulo) [0-9]+$")]
    private static partial Regex ByPlace();
}
