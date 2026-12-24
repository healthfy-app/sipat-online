using SipatOnline.BuildingBlocks.Application.Passwords;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>
/// Someone with no e-mail forgot the password: it becomes a request of help in their name, where who takes care of the
/// account already looks. A collaborator's goes to the administration of the company, when the company lets its people ask;
/// an administrator's goes to the operation. Asked twice, it is the request that is already there.
/// </summary>
public sealed class PasswordHelp(HelpOpening opening, IHelpDirectory directory) : IPasswordHelp
{
    public async Task AskAsync(Guid tenantId, Guid userId, bool administrator, CancellationToken cancellationToken)
    {
        var enabled = await directory.EnabledAsync(tenantId, cancellationToken);
        if (!administrator && !enabled) return;
        var viewer = new HelpViewer(tenantId, userId, Operation: false, administrator ? CompanyReach.Administrator : CompanyReach.Collaborator, enabled);
        var ask = new HelpAsk(administrator ? "pessoas" : "cadastro", administrator ? PasswordHelpWords.OfAdministrator : PasswordHelpWords.OfCollaborator);
        // a refusal here (too many waiting, written too fast) is not told to who is at the login page
        await opening.OpenAsync(viewer, ask, toOperation: administrator, originId: null, cancellationToken);
    }
}
