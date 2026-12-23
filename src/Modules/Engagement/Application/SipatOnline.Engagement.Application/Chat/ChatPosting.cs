using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Puts a message in a group, and gives it back as who wrote it reads it.</summary>
public sealed class ChatPosting(IChatPosts posts, IChatDirectory directory, TimeProvider clock)
{
    public async Task<ChatMessage> PostAsync(ChatViewer viewer, ChatPlace place, string body, CancellationToken cancellationToken)
    {
        var post = ChatPost.Write(viewer.Tenant, place.Unit, viewer.User, viewer.Operation, body, clock.GetUtcNow());
        await posts.AddAsync(post, place, cancellationToken);
        var picture = viewer.Operation ? null : await directory.PictureAsync(viewer.User, cancellationToken);
        return new ChatMessage(post.Id, post.AuthorId, viewer.Operation ? SpeakerNames.Operation : viewer.Name, picture, true,
            post.FromOperation, post.Body, post.SentAt, false, viewer.Moderates && await posts.ModeratedAsync(viewer, post.Id, cancellationToken));
    }
}
