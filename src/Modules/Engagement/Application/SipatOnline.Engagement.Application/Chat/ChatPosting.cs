using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Puts a message in a group: kept, told to who reads the group, and read by who wrote it.</summary>
public sealed class ChatPosting(IChatPosts posts, IChatPace pace, IChatPresence presence, IChatDirectory directory, TimeProvider clock)
{
    public async Task<ChatMessage> PostAsync(ChatViewer viewer, ChatPlace place, string body, CancellationToken cancellationToken)
    {
        var post = ChatPost.Write(viewer.Tenant, place.Unit, viewer.User, viewer.Operation, body, clock.GetUtcNow());
        await posts.AddAsync(post, cancellationToken);
        pace.Wrote(viewer.Tenant, place, post.Id);
        await presence.MarkAsync(viewer, place, post.Id, cancellationToken);
        var picture = viewer.Operation ? null : await directory.PictureAsync(viewer.User, cancellationToken);
        return new ChatMessage(post.Id, post.AuthorId, viewer.Operation ? SpeakerNames.Operation : viewer.Name, picture, true,
            post.FromOperation, post.Body, post.SentAt, false, viewer.Moderates && await posts.ModeratedAsync(viewer, post.Id, cancellationToken));
    }
}
