namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>Who a letter goes to, as the platform has it and not as the screen says it: the name, and whether it is a client or a company of the market.</summary>
public sealed record LetterCompany(string Name, bool IsClient);
