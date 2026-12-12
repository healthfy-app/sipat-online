namespace SipatOnline.Engagement.Application.Help;

/// <param name="Side">requester, company or operation.</param>
/// <param name="By">Who of the operation wrote it; only the operation knows.</param>
public sealed record HelpMessage(long Id, string Side, string Author, string? Picture, bool Mine, string Body, DateTimeOffset SentAt, string? By);
