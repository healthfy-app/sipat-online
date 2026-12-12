using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Links;

public sealed class ChangeSignupLink(CompanyPeopleAccess people, SignupLinkAccess access, SignupLinkEditor editor, SignupLinkSaver saver)
    : IUseCase<ChangeSignupLinkCommand, SignupLinkView>
{
    public async Task<Result<SignupLinkView>> HandleAsync(ChangeSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return Result<SignupLinkView>.Failure(manager.Error);
        var found = await access.FindAsync(manager.Value, command.Id, cancellationToken);
        if (!found.IsSuccess) return Result<SignupLinkView>.Failure(found.Error);
        var applied = await editor.ApplyAsync(found.Value, command.Settings, manager.Value.Reach, cancellationToken);
        return applied.IsSuccess
            ? await saver.SaveAsync(applied.Value, "signup.link.changed", cancellationToken)
            : Result<SignupLinkView>.Failure(applied.Error);
    }
}
