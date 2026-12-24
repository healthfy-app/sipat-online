using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Tenancy.Application.Letters;

/// <summary>The last time the operation wrote to a company, so nobody writes to it twice by mistake.</summary>
public sealed record LastLetter(Guid CompanyId, DateTimeOffset WrittenAt, LetterChannel Channel, string To);
