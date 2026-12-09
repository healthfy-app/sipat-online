using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>A new link of the company, with a key drawn for it.</summary>
public sealed class CreateSignupLink(CompanyPeopleAccess people, ISignupLinkStore links, SignupLinkEditor editor, SignupLinkKeys keys, SignupLinkSaver saver, TimeProvider clock)
    : IUseCase<CreateSignupLinkCommand, SignupLinkView>
{
    public async Task<Result<SignupLinkView>> HandleAsync(CreateSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<SignupLinkView>.Failure(manager.Error);
        var (tenantId, reach, me) = manager.Value;
        var tenant = tenantId.Value;
        if (await links.CountLinksAsync(tenant, cancellationToken) >= SignupLinkLimits.MaximumLinks) return Result<SignupLinkView>.Failure(SignupLinkErrors.TooMany);

        var blank = new SignupLinkRecord { Id = Guid.NewGuid(), TenantId = tenant, CreatedAt = clock.GetUtcNow(), CreatedBy = me ?? Guid.Empty };
        var applied = await editor.ApplyAsync(blank, command.Settings, reach, cancellationToken);
        return applied.IsSuccess
            ? await saver.SaveAsync(keys.WithKey(applied.Value), "signup.link.created", cancellationToken)
            : Result<SignupLinkView>.Failure(applied.Error);
    }
}
