using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>Puts a message in a group, and gives it back as who wrote it reads it.</summary>
public sealed class ChatPosting(IChatPosts posts, IChatDirectory directory, TimeProvider clock)
{
    public async Task<ChatMessage> PostAsync(ChatViewer viewer, ChatPlace place, string body, CancellationToken cancellationToken)
    {
        var post = ChatPost.Write(new ChatVoice(viewer.Tenant, viewer.User, viewer.Operation), place.Unit, body, clock.GetUtcNow());
        await posts.AddAsync(post, place, cancellationToken);
        var picture = viewer.Operation ? null : await directory.PictureAsync(viewer.User, cancellationToken);
        var moderated = viewer.Moderates && await posts.ModeratedAsync(viewer, post.Id, cancellationToken);
        return ChatMessageView.Of(viewer, new ChatLine(post.Id, post.AuthorId, post.FromOperation, post.Body, post.SentAt, TakenDown: false), viewer.Name, picture, moderated, authorModerated: false);
    }
}
