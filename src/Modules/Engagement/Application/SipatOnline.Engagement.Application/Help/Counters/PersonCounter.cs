using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>
/// A participant, or a coordinator, asking the administration of their own company. A person reaches only their own
/// requests. The administration does not ask itself: it answers, and asks the operation.
/// </summary>
public sealed class PersonCounter(HelpAccess access) : IHelpCounter
{
    public HelpCounter Kind => HelpCounter.Person;

    public async Task<Result<HelpViewer>> SeatAsync(CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        if (found.Value.Administers) return Result<HelpViewer>.Failure(HelpErrors.AdministrationAnswers);
        return found.Value.Enabled ? found : Result<HelpViewer>.Failure(HelpErrors.Unavailable);
    }

    public HelpScope ScopeOf(HelpViewer viewer) => HelpScope.Mine(viewer);

    public Result<HelpSide> SideFor(HelpViewer viewer, HelpRequest request) => Result<HelpSide>.Success(HelpSide.Requester);

    public bool MarksRead(HelpViewer viewer) => true;

    public HelpReader ReaderFor(HelpViewer viewer, HelpRequest request) => new(viewer.User, Asking: true, CanAnswer: false, Operation: false, SeesTies: false);
}
