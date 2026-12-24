namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The moderation's list: one page of it, and how many comments there are of each kind.</summary>
/// <param name="InPlan">The company's plan has the comments; without it the participants see none, and the operation still moderates what was written.</param>
public sealed record CommentDesk(bool Enabled, bool Operation, CommentCounts Counts, IReadOnlyList<CommentTraining> Trainings,
    IReadOnlyList<ModeratedComment> Items, bool More, bool InPlan);
