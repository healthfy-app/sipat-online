using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A message of the chat as one person reads it.</summary>
public static class ChatMessageView
{
    /// <summary>
    /// The operation writes as itself, without a picture. What was taken down keeps its place, and only who moderates it
    /// reads what it said. Who moderates may silence the author when it is someone else, not of the operation, of their reach.
    /// </summary>
    /// <param name="name">The author's name; null when the account is gone.</param>
    /// <param name="picture">The link to the author's picture, if they have one.</param>
    /// <param name="moderated">Who reads moderates this message.</param>
    /// <param name="authorModerated">Who reads moderates its author.</param>
    public static ChatMessage Of(ChatViewer viewer, ChatLine line, string? name, string? picture, bool moderated, bool authorModerated) =>
        new(line.Id, line.AuthorId,
            line.FromOperation ? SpeakerNames.Operation : name ?? SpeakerNames.Unknown,
            line.FromOperation ? null : picture,
            line.AuthorId == viewer.User, line.FromOperation,
            !line.TakenDown || moderated ? line.Body : null, line.SentAt, line.TakenDown,
            moderated, line.AuthorId != viewer.User && !line.FromOperation && authorModerated);
}
