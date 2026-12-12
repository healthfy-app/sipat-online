namespace SipatOnline.Identity.Application.Import;

/// <summary>How a cell of the sheet is read: a blank cell is "not informed".</summary>
public static class SheetText
{
    public static bool IsBlank(string? value) => string.IsNullOrWhiteSpace(value);

    public static string? Trimmed(string? value) => IsBlank(value) ? null : value!.Trim();

    /// <summary>What a line names someone by: the login, or the registration when there is no login.</summary>
    public static string? Lookup(string? login, string? registration) => IsBlank(login) ? registration : login;
}
