namespace SipatOnline.Engagement.Domain.Help;

/// <summary>One message of a request, from one of its sides.</summary>
public sealed record HelpEntry(long Id, long RequestId, Guid TenantId, Guid AuthorId, HelpSide Side, string Body, DateTimeOffset SentAt)
{
    public static HelpEntry Of(HelpRequest request, Guid author, HelpSide side, string body, DateTimeOffset now) =>
        new(0, request.Id, request.TenantId, author, side, body, now);

    /// <summary>The same words again from the same hand, a moment later: a second tap, or a retry on a bad connection.</summary>
    public bool Repeats(Guid author, HelpSide side, string body, DateTimeOffset now, TimeSpan within) =>
        AuthorId == author && Side == side && Body == body && now - SentAt < within;
}
