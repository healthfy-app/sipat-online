using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>A link of the company that whoever asks has: of a coordinator, only the ones of their units that let nobody in by themselves.</summary>
public sealed class SignupLinkAccess(CompanyPeopleAccess people, ISignupLinkStore links, SignupLimitOptions limits)
{
    public async Task<Result<SignupLinkRecord>> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        return manager.IsSuccess ? await FindAsync(manager.Value, id, cancellationToken) : Result<SignupLinkRecord>.Failure(manager.Error);
    }

    public async Task<Result<SignupLinkRecord>> FindAsync(CompanyManager manager, Guid id, CancellationToken cancellationToken)
    {
        var link = await links.FindAsync(manager.Tenant.Value, id, cancellationToken);
        return link is null || !SignupLinkReach.IsTheirs(manager.Reach, link)
            ? Result<SignupLinkRecord>.Failure(SignupLinkErrors.NotFound)
            : Result<SignupLinkRecord>.Success(link);
    }

    /// <summary>Whoever may make one more, while the company has room for it.</summary>
    public async Task<Result<CompanyManager>> MakerAsync(CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        return manager.IsSuccess && await links.CountLinksAsync(manager.Value.Tenant.Value, cancellationToken) >= limits.Links
            ? Result<CompanyManager>.Failure(SignupLinkErrors.TooMany(limits.Links))
            : manager;
    }
}
