using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>One side of the help: who may sit there, which requests it reaches, and how it writes and reads them.</summary>
public interface IHelpCounter
{
    HelpCounter Kind { get; }

    /// <summary>Who is at this side now, or why they may not be.</summary>
    Task<Result<HelpViewer>> SeatAsync(CancellationToken cancellationToken);

    HelpScope ScopeOf(HelpViewer viewer);

    /// <summary>The side a message written here is from; a failure when this request is not theirs to write in or close.</summary>
    Result<HelpSide> SideFor(HelpViewer viewer, HelpRequest request);

    /// <summary>Whether reading here counts as the side that asked having read.</summary>
    bool MarksRead(HelpViewer viewer);

    HelpReader ReaderFor(HelpViewer viewer, HelpRequest request);
}
