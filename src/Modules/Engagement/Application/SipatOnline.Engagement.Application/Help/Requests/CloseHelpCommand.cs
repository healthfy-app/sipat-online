using SipatOnline.Engagement.Application.Help.Counters;

namespace SipatOnline.Engagement.Application.Help.Requests;

public sealed record CloseHelpCommand(HelpCounter Counter, long Id);
