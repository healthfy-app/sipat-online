using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>A request as one side of the help reaches it.</summary>
public sealed record HelpAtCounter(IHelpCounter Counter, HelpViewer Viewer, HelpRequest Request)
{
    public HelpReader Reader => Counter.ReaderFor(Viewer, Request);
}
