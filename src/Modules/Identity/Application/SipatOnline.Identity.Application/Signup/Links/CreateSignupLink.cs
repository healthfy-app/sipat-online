using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>A new link of the company, with a key drawn for it.</summary>
public sealed class CreateSignupLink(SignupLinkAccess access, SignupLinkEditor editor, SignupLinkKeys keys, SignupLinkSaver saver, TimeProvider clock)
    : IUseCase<CreateSignupLinkCommand, SignupLinkView>
{
    public async Task<Result<SignupLinkView>> HandleAsync(CreateSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var maker = await access.MakerAsync(cancellationToken);
        if (!maker.IsSuccess) return maker.Error;
        var (tenant, reach, me) = maker.Value;

        var blank = new SignupLinkRecord { Id = Guid.NewGuid(), TenantId = tenant, CreatedAt = clock.GetUtcNow(), CreatedBy = me ?? Guid.Empty };
        var applied = await editor.ApplyAsync(blank, command.Settings, reach, cancellationToken);
        return applied.IsSuccess
            ? await saver.AddAsync(keys.WithKey(applied.Value), cancellationToken)
            : applied.Error;
    }
}
