namespace SipatOnline.Identity.Domain.Users;

/// <summary>A field of the record that may be left empty: <c>Value</c> is null when it was. A result has no way of holding a null itself.</summary>
public sealed record OptionalText(string? Value);
