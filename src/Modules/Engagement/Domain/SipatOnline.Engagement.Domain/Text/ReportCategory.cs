namespace SipatOnline.Engagement.Domain.Text;

/// <summary>What a report says is wrong with a message or a comment.</summary>
public static class ReportCategory
{
    public const string Other = "outro";
    private static readonly string[] Serious = ["racismo", "assedio", "ameaca"];

    public static string Of(string? value) => value is "ofensa" || Serious.Contains(value) ? value! : Other;

    /// <summary>Discrimination, harassment and threats: the message leaves the group at once and is kept as evidence.</summary>
    public static bool IsSerious(string category) => Serious.Contains(category);
}
