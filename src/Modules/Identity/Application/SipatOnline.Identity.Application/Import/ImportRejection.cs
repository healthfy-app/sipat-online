namespace SipatOnline.Identity.Application.Import;

/// <summary>A line the sheet does not take: its number, the login it brought (or would get) and why.</summary>
public sealed record ImportRejection(int Row, string? Login, string Message);
