using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The link of a key at the company's address, or the door of its login page, while it takes people; and why not, when it does not.</summary>
public sealed class SignupLinkFinder(ITenantContext tenantContext, ISignupLinks links, TimeProvider clock)
{
    public Task<Result<SignupLinkState>> FindAsync(bool door, string? key, CancellationToken cancellationToken) =>
        door ? FindDoorAsync(cancellationToken) : FindOpenAsync(key, cancellationToken);

    /// <summary>The door of the company, in the table from now on: the first one to ask by it finds it as it comes.</summary>
    public async Task<SignupLinkState> KeptDoorAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        await links.KeepDoorAsync(tenant, clock.GetUtcNow(), cancellationToken);
        return await links.DoorAsync(tenant, clock.GetUtcNow(), cancellationToken);
    }

    /// <summary>Why the link took nobody else: closed, out of time, full, or with another key now.</summary>
    public async Task<DomainError> WhyClosedAsync(SignupLinkState link, CancellationToken cancellationToken) =>
        await links.ByIdAsync(link.Id, link.KeyHash, cancellationToken) is { } found ? Closed(found) ?? SignupErrors.UnknownLink : SignupErrors.UnknownLink;

    private async Task<Result<SignupLinkState>> FindOpenAsync(string? typed, CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant || SignupKey.Normalize(typed) is not { } key)
            return Result<SignupLinkState>.Failure(SignupErrors.UnknownLink);
        var link = await links.ByKeyAsync(tenant, SignupKey.Hash(key), cancellationToken);
        if (link is null) return Result<SignupLinkState>.Failure(SignupErrors.UnknownLink);
        return Closed(link) is { } closed ? Result<SignupLinkState>.Failure(closed) : Result<SignupLinkState>.Success(link);
    }

    private async Task<Result<SignupLinkState>> FindDoorAsync(CancellationToken cancellationToken)
    {
        if (tenantContext.CurrentTenantId is not { IsEmpty: false } tenant) return Result<SignupLinkState>.Failure(SignupErrors.UnknownLink);
        var door = await links.DoorAsync(tenant, clock.GetUtcNow(), cancellationToken);
        return Closed(door) is { } closed ? Result<SignupLinkState>.Failure(closed) : Result<SignupLinkState>.Success(door);
    }

    private DomainError? Closed(SignupLinkState link) =>
        link.AtLogin ? link.IsOpen ? null : SignupErrors.DoorClosed
        : !link.IsOpen ? SignupErrors.LinkClosed
        : link.ExpiresAt <= clock.GetUtcNow() ? SignupErrors.LinkExpired
        : link.UsedCount >= link.MaxPeople ? SignupErrors.LinkFull
        : null;
}
