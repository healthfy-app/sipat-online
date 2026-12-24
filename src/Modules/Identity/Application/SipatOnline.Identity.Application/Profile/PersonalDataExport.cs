using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;

namespace SipatOnline.Identity.Application.Profile;

/// <summary>What the platform keeps about whoever is signed in, read for them to keep (LGPD, art. 18). Every reading is written down.</summary>
public sealed class PersonalDataExport(ICurrentActor actor, IPersonalDataQueries queries, AuditedChange audited, AuditLines lines, TimeProvider clock)
{
    public async Task<Result<PersonalData>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(actor.UserId, out var userId)) return Result<PersonalData>.Failure(IdentityErrors.NotSignedIn);
        if (await queries.OfAsync(userId, clock.GetUtcNow(), cancellationToken) is not { } data)
            return Result<PersonalData>.Failure(IdentityErrors.NotSignedIn);
        return await audited.RunAsync(
            _ => Task.FromResult(Result<PersonalData>.Success(data)),
            _ => lines.Account(ProfileAuditActions.DataExported, userId),
            cancellationToken);
    }
}
