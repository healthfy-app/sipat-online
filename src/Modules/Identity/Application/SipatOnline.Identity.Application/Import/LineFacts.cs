using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What the checks of a line found before the update or the creation: what it says, the login it names, where the person
/// goes, and what makes the line theirs in the sheet.
/// </summary>
public sealed record LineFacts(ImportRow Row, SheetLine Line, LoginIdentifier? Login, LinePlace Place, string? SheetKey)
{
    /// <summary>The login a refusal shows: the one the line named, if any.</summary>
    public string? ShownLogin => Login?.Value;
}
