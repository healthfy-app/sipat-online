using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

/// <summary>The side that asked has read up to <paramref name="LastId"/>.</summary>
public sealed record ReadHelpCommand(HelpCounter Counter, long Id, long LastId);
