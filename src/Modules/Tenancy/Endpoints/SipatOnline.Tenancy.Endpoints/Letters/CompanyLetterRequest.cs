using SipatOnline.Tenancy.Application.Letters;

namespace SipatOnline.Tenancy.Endpoints.Letters;

/// <summary>The name of the company and whether it is a client are read from the database: a screen that still sends them is not listened to.</summary>
public sealed record CompanyLetterRequest(Guid CompanyId, string? Channel, string? To, string? Subject, string? Text, string? Look)
{
    public CompanyLetterDraft Draft() => new(CompanyId, Channel, To, Subject, Text, Look);
}
