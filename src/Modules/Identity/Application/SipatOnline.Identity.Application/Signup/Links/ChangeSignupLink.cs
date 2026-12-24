using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>Changes what the company says a link is: name, place, limit, date and what its form asks. The key in its address stays.</summary>
public sealed class ChangeSignupLink(CompanyPeopleAccess people, SignupLinkAccess access, SignupLinkEditor editor, SignupLinkSaver saver)
    : IUseCase<ChangeSignupLinkCommand, SignupLinkView>
{
    public async Task<Result<SignupLinkView>> HandleAsync(ChangeSignupLinkCommand command, CancellationToken cancellationToken)
    {
        var manager = await people.ManagerAsync(cancellationToken);
        if (!manager.IsSuccess) return manager.Error;
        var found = await access.FindAsync(manager.Value, command.Id, cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var applied = await editor.ApplyAsync(found.Value, command.Settings, manager.Value.Reach, cancellationToken);
        if (!applied.IsSuccess) return applied.Error;
        return await saver.UpdateAsync(applied.Value, SignupAuditActions.LinkChanged, cancellationToken);
    }
}
