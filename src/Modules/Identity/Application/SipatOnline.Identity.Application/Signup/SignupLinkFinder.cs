using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The link of a key at the company's address, or the door of its login page, while it takes people; and why not, when it does not.</summary>
public sealed class SignupLinkFinder(ITenantContext tenantContext, ISignupLinks links, TimeProvider clock)
{
    public Task<Result<SignupLinkRecord>> FindAsync(bool door, string? key, CancellationToken cancellationToken) =>
        door ? FindDoorAsync(cancellationToken) : FindOpenAsync(key, cancellationToken);

    /// <summary>The door of the company, in the table from now on: the first one to ask by it finds it as it comes.</summary>
    public async Task<SignupLinkRecord> KeptDoorAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        await links.KeepDoorAsync(tenant, clock.GetUtcNow(), cancellationToken);
        return await links.DoorAsync(tenant, clock.GetUtcNow(), cancellationToken);
    }

    /// <summary>Why the link took nobody else: closed, out of time, full, or with another key now.</summary>
    public async Task<DomainError> WhyClosedAsync(SignupLinkRecord link, CancellationToken cancellationToken) =>
        await links.ByIdAsync(link.Id, link.KeyHash, cancellationToken) is { } found ? Closed(found) ?? SignupErrors.UnknownLink : SignupErrors.UnknownLink;

    private async Task<Result<SignupLinkRecord>> FindOpenAsync(string? typed, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || SignupKey.Normalize(typed) is not { } key)
            return Result<SignupLinkRecord>.Failure(SignupErrors.UnknownLink);
        var link = await links.ByKeyAsync(tenant, SignupKey.Hash(key), cancellationToken);
        if (link is null) return Result<SignupLinkRecord>.Failure(SignupErrors.UnknownLink);
        return Closed(link) is { } closed ? Result<SignupLinkRecord>.Failure(closed) : Result<SignupLinkRecord>.Success(link);
    }

    private async Task<Result<SignupLinkRecord>> FindDoorAsync(CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant) return Result<SignupLinkRecord>.Failure(SignupErrors.UnknownLink);
        var door = await links.DoorAsync(tenant, clock.GetUtcNow(), cancellationToken);
        return Closed(door) is { } closed ? Result<SignupLinkRecord>.Failure(closed) : Result<SignupLinkRecord>.Success(door);
    }

    private DomainError? Closed(SignupLinkRecord link) => link.SituationAt(clock.GetUtcNow()) switch
    {
        SignupLinkSituation.Closed => link.AtLogin ? SignupErrors.DoorClosed : SignupErrors.LinkClosed,
        SignupLinkSituation.Expired => SignupErrors.LinkExpired,
        SignupLinkSituation.Full => SignupErrors.LinkFull,
        _ => null
    };
}
