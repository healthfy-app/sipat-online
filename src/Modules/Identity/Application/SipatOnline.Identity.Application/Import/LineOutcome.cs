namespace SipatOnline.Identity.Application.Import;

/// <summary>What one line of the sheet comes to.</summary>
public abstract record LineOutcome
{
    /// <summary>What makes two lines of the sheet the same person: the login, or the name when there is neither login nor registration.</summary>
    public string? SheetKey { get; init; }
}
