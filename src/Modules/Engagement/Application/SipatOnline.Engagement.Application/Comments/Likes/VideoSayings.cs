namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Everything said about one video, all the time: the words of its likes and the comments (the newest first), and the answers (the oldest first).</summary>
public sealed record VideoSayings(IReadOnlyList<LikeFeedback> Feedback, IReadOnlyList<SaidComment> Comments, IReadOnlyList<SaidComment> Answers, SpokenNames Names);
