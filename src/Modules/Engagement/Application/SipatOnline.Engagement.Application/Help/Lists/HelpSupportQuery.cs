namespace SipatOnline.Engagement.Application.Help.Lists;

/// <param name="View">open, closed or all.</param>
public sealed record HelpSupportQuery(string? View, int Offset);
