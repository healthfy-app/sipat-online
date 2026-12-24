namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>What was said about a video, as it is read: the words of its likes, and each comment with its whole conversation.</summary>
public static class VideoLikeConversationView
{
    public static VideoLikeConversation Of(VideoSayings said)
    {
        var names = said.Names;
        var answers = said.Answers.ToLookup(answer => answer.ParentId);
        return new VideoLikeConversation(
            said.Feedback.Select(words => new VideoLikeWords(names.Person(words.PersonId), names.Company(words.CompanyId), words.Body, words.At)).ToArray(),
            said.Comments.Select(comment => new VideoLikeThread(names.Person(comment.AuthorId, comment.FromOperation), names.Company(comment.CompanyId), comment.Body, comment.SentAt,
                answers[comment.Id].Select(answer => new VideoLikeWords(names.Person(answer.AuthorId, answer.FromOperation), names.Company(answer.CompanyId), answer.Body, answer.SentAt,
                    Likes: answer.Likes)).ToArray(), comment.Likes)).ToArray());
    }
}
