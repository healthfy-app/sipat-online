using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <param name="View">all, questions, reported or removed.</param>
public sealed record CommentDeskFilter(string? View, Guid? TrainingId, PeopleScope Scope, string? Search, long? Before)
{
    public const string Questions = "questions", Reported = "reported", Removed = "removed";
}
