using SipatOnline.Tenancy.Application.Letters;

namespace SipatOnline.Tenancy.Endpoints.Letters;

public sealed record CompanyLetterRequest(Guid CompanyId, string? CompanyName, bool IsClient, string? Channel, string? To, string? Subject, string? Text, string? Look)
{
    public CompanyLetterDraft Draft() => new(CompanyId, CompanyName, IsClient, Channel, To, Subject, Text, Look);
}
