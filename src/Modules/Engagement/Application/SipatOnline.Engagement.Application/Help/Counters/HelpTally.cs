using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help.Counters;

/// <summary>How many requests there are of one kind and status.</summary>
public sealed record HelpTally(bool ToOperation, HelpStatus Status, int Count);
