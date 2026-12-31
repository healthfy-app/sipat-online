using SipatOnline.Tenancy.Domain.Entries;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>Which entries are asked for: a list of the screen, what somebody typed, the orders of one company, what a number of the top counts. With nothing asked, every one.</summary>
/// <param name="Search">Looked for in the company, its address, the buyer, the e-mail, the number of the order, the CNPJ and the telephone.</param>
public sealed record EntryFilter(EntryGroup? Group = null, string? Search = null, Guid? CompanyId = null, EntryFigure? Figure = null);
