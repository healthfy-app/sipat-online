using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Tenancy.Application.Letters;

public sealed record SendCompanyLetterCommand(CompanyLetterDraft Draft);
