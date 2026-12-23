namespace SipatOnline.Engagement.Application.Comments;

/// <summary>Who of a company is silenced: reads, and writes neither comments nor in the chat. One list for both.</summary>
public interface IMuteList
{
    /// <summary>Silences or lets write again. False when it already was so, even at this very moment.</summary>
    Task<bool> SetAsync(Guid tenant, Guid user, bool muted, Guid by, string? reason, DateTimeOffset now, CancellationToken cancellationToken);
}
