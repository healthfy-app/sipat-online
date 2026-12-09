namespace SipatOnline.Identity.Application.Import;

/// <summary>How many more people fit in a company with a limit, and what a line that does not fit reads.</summary>
public sealed record CompanySeats(int Room, string Refusal);
