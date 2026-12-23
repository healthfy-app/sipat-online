namespace SipatOnline.Learning.Application.Activities;

/// <summary>The games of a participant's day, in the revision of the day they were delivered with.</summary>
/// <param name="OpensOn">The date the day of the games opens on; null when it is open since it was delivered.</param>
/// <param name="EndsAt">When the training of the day ends; null when the day has no training to end.</param>
public sealed record LearningActivities(Guid RevisionId, IReadOnlyList<LearningActivity> Items, DateOnly? OpensOn = null,
    DateTimeOffset? EndsAt = null)
{
    /// <summary>
    /// The activity the page means. A game is known by its place in the day, and the company may change the day while the
    /// page is open: a page that says which game it showed has the answer kept for that game, wherever it is now.
    /// </summary>
    public LearningActivity? Find(string activityId, Guid? gameId, Guid? lessonId)
    {
        var named = Items.FirstOrDefault(item => item.Id == activityId);
        if (gameId is not Guid game || named?.Module.Id == game) return named;
        return Items.FirstOrDefault(item => item.Module.Id == game && item.LessonId == lessonId)
            ?? Items.FirstOrDefault(item => item.Module.Id == game);
    }
}
