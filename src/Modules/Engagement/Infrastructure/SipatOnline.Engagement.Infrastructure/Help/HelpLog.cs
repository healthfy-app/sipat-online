using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Help;

namespace SipatOnline.Engagement.Infrastructure.Help;

public sealed class HelpLog(ILogger<HelpLog> logger) : IHelpLog
{
    public void PasswordNotAsked(Guid tenantId, Guid userId, DomainError? refusal) =>
        logger.LogWarning("Nobody was told that account {UserId} of company {CompanyId} forgot the password: {Reason}", userId, tenantId, refusal?.Code ?? "help.unavailable");
}
