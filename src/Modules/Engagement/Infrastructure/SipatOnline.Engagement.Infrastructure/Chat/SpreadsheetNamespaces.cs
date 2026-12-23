namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>
/// The XML namespaces of an .xlsx. They are names that look like addresses: nobody opens them, and whoever reads the file
/// compares them letter by letter.
/// </summary>
internal static class SpreadsheetNamespaces
{
    public const string Sheets = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>What a part of the document is to another: its sheets, its styles.</summary>
    public const string Document = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    /// <summary>The file itself: what it holds, and what each part is.</summary>
    public const string Package = "http://schemas.openxmlformats.org/package/2006";
}
