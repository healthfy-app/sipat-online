using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>One request, as one side of the help reaches it.</summary>
public sealed record HelpRequestQuery(HelpCounter Counter, long Id);
