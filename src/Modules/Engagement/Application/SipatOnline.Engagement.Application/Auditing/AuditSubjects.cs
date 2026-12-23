using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Auditing;

/// <summary>What the lines of the chat, the comments and the help are about when it is a person or a company, always by the same word.</summary>
public static class AuditSubjects
{
    /// <summary>A person: the subject is their account.</summary>
    public const string Person = "user";

    private const string Company = "tenant";

    /// <summary>A person of the company of the request.</summary>
    public static AuditRecord OnPerson(this AuditLines lines, string action, Guid person) => lines.Here(action, Person, person);

    /// <summary>A company as a whole, also when the operation changes it from outside.</summary>
    public static AuditRecord OnCompany(this AuditLines lines, string action, Guid company) => lines.In(new TenantId(company), action, Company, company);
}
