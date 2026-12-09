namespace SipatOnline.Engagement.Application.Help.Lists;

/// <param name="View">waiting, answered, closed or all.</param>
public sealed record HelpDeskQuery(string? View, string? Subject, string? Search, int Offset);
