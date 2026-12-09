using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>
/// The operation at its own address: it answers the support of every company. What the people of each company ask their
/// administration it reads, to know what is asked the most, and does not answer here.
/// </summary>
public sealed class OperationCounter(HelpAccess access) : IHelpCounter
{
    public HelpCounter Kind => HelpCounter.Operation;

    public Task<Result<HelpViewer>> SeatAsync(CancellationToken cancellationToken) => Task.FromResult(access.Operation());

    public HelpScope ScopeOf(HelpViewer viewer) => HelpScope.Everything;

    public Result<HelpSide> SideFor(HelpViewer viewer, HelpRequest request) =>
        request.ToOperation ? Result<HelpSide>.Success(HelpSide.Operation) : Result<HelpSide>.Failure(HelpErrors.CompanyAnswersThis);

    public bool MarksRead(HelpViewer viewer) => false;

    public HelpReader ReaderFor(HelpViewer viewer, HelpRequest request) =>
        new(viewer.User, Asking: false, CanAnswer: request.ToOperation, Operation: true, SeesTies: true);
}
