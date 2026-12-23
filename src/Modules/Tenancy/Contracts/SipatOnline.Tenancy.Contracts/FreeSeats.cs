namespace SipatOnline.Tenancy.Contracts;

/// <summary>The places left in a company with a limit, and what whoever finds none is told.</summary>
public sealed record FreeSeats(int Count, string WhenNone);
