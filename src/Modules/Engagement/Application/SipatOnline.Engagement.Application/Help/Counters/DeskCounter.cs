using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>
/// The administration of a company answering its people; a coordinator answers the collaborators of their units. The
/// operation, inside the company, does what the administration does, as its team.
/// </summary>
public sealed class DeskCounter(HelpAccess access) : IHelpCounter
{
    public HelpCounter Kind => HelpCounter.Desk;

    public async Task<Result<HelpViewer>> SeatAsync(CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found;
        return found.Value.Answers ? found : Result<HelpViewer>.Failure(HelpErrors.AnswerersOnly);
    }

    public HelpScope ScopeOf(HelpViewer viewer) => HelpScope.ToAnswer(viewer);

    public Result<HelpSide> SideFor(HelpViewer viewer, HelpRequest request) => Result<HelpSide>.Success(viewer.AnswersAs);

    public bool MarksRead(HelpViewer viewer) => false;

    public HelpReader ReaderFor(HelpViewer viewer, HelpRequest request) =>
        new(viewer.User, Asking: false, CanAnswer: !viewer.Partner, viewer.Operation, SeesTies: viewer.Administers && !viewer.Partner);
}
