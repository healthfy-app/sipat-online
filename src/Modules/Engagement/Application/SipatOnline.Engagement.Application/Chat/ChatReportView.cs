using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Mutes;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>A reported message as who moderates it reads it.</summary>
public static class ChatReportView
{
    /// <summary>The message is read whole, even when it was taken down: they decide about it.</summary>
    /// <param name="group">The name of the group it was written in.</param>
    /// <param name="name">The author's name; null when the account is gone.</param>
    /// <param name="authorModerated">Who reads moderates its author.</param>
    public static ChatReport Of(ChatViewer viewer, ReportedMessage message, string group, string? name, bool authorModerated) =>
        new(message.ReportId, message.MessageId, group, SpeakerNames.Of(name, message.FromOperation), message.AuthorId, message.Body, message.Category, message.Reason,
            message.ReportedAt, message.Removed, message.Hidden, message.AuthorId == viewer.User, MuteRule.Allows(viewer.User, message.AuthorId, message.FromOperation, authorModerated));
}
