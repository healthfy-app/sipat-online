namespace SipatOnline.Engagement.Application.Help.Counters;

/// <param name="Participants">The people of every company who wait for their administration.</param>
public sealed record HelpOperationCounts(int Waiting, int Answered, int Closed, int Participants);
