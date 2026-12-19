using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>
/// What the administration of a company asks the operation. It is the company's, so anyone who administers it reads it
/// and goes on. The operation, inside the company, answers it instead of asking.
/// </summary>
public sealed class SupportCounter(HelpAccess access) : IHelpCounter
{
    public HelpCounter Kind => HelpCounter.Support;

    public async Task<Result<HelpViewer>> SeatAsync(CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        return found.Value.Administers && !found.Value.Partner ? found : Result<HelpViewer>.Failure(HelpErrors.SupportIsAdministrators);
    }

    public HelpScope ScopeOf(HelpViewer viewer) => HelpScope.Support(viewer);

    public Result<HelpSide> SideFor(HelpViewer viewer, HelpRequest request) =>
        Result<HelpSide>.Success(viewer.Operation ? HelpSide.Operation : HelpSide.Requester);

    /// <summary>What the operation answered is news for the company, not for the operation looking at it.</summary>
    public bool MarksRead(HelpViewer viewer) => !viewer.Operation;

    public HelpReader ReaderFor(HelpViewer viewer, HelpRequest request) =>
        new(viewer.User, Asking: !viewer.Operation, CanAnswer: viewer.Operation, viewer.Operation, SeesTies: true);
}
