using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Accounts;

/// <summary>The lines the history keeps about people's accounts, under the names in <see cref="Users.UserAuditActions"/>.</summary>
public static class AccountLines
{
    private const string Subject = "user";

    /// <summary>What was done to an account of the company.</summary>
    public static AuditRecord Account(this AuditLines lines, TenantId company, string action, Guid userId) =>
        lines.In(company, action, Subject, userId);
}
