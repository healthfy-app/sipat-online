using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

public sealed record WriteHelpCommand(HelpCounter Counter, long Id, string? Text);
