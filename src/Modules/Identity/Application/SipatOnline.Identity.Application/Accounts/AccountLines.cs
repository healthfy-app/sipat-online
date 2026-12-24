using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>The lines the history keeps about people's accounts, under the names in <see cref="UserAuditActions"/>.</summary>
public static class AccountLines
{
    private const string Subject = "user";

    /// <summary>What was done to an account of the company, or of the operation itself, which is of none.</summary>
    public static AuditRecord Account(this AuditLines lines, TenantId? company, string action, Guid userId) =>
        lines.In(company, action, Subject, userId);

    /// <summary>What someone did about a person where they are asking: in a company, or in none.</summary>
    public static AuditRecord Account(this AuditLines lines, string action, Guid userId) => lines.Here(action, Subject, userId);

    /// <summary>What was done to many accounts at once: the subject says what, and to how many.</summary>
    public static AuditRecord Accounts(this AuditLines lines, TenantId company, string action, string subject) =>
        lines.In(company, action, Subject, subject);

    /// <summary>The units given to people and the ones taken from them, a line for each: the subject is the person and the unit.</summary>
    public static IEnumerable<AuditRecord> Coordination(
        this AuditLines lines, TenantId company, IEnumerable<CoordinationLink> given, IEnumerable<CoordinationLink> taken)
    {
        return given.Select(link => Line(UserAuditActions.CoordinationGiven, link))
            .Concat(taken.Select(link => Line(UserAuditActions.CoordinationRemoved, link)));

        AuditRecord Line(string action, CoordinationLink link) => lines.In(company, action, Subject, $"{link.UserId:D}:{link.UnitId:D}");
    }

    /// <summary>The access of people given or taken: a line for each whose access did change, and for each unit that went with it.</summary>
    public static IReadOnlyList<AuditRecord> Access(this AuditLines lines, TenantId company, string action, AccessChange change) =>
        [.. change.Changed.Select(userId => lines.Account(company, action, userId)), .. lines.Coordination(company, [], change.Uncoordinated)];
}
