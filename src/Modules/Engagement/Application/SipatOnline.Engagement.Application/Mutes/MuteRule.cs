namespace SipatOnline.Engagement.Application.Mutes;

/// <summary>
/// Whom a message or a comment lets who reads it silence, the same in the chat and under the videos: someone else, not of
/// the operation, of their reach. It is what <see cref="SetMute"/> accepts, so no one is offered what would be refused.
/// </summary>
public static class MuteRule
{
    public static bool Allows(Guid reader, Guid author, bool fromOperation, bool reached) => author != reader && !fromOperation && reached;
}
