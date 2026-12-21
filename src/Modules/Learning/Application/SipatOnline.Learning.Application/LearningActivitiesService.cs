using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application;

/// <summary>
/// The games of a participant's day: which there are, and what they answered and said of each. A day of a training that
/// ended is refused when the company has a term.
/// </summary>
public sealed class LearningActivitiesService(
    ITenantContext tenantContext, ICurrentActor actor, ILearningEngagementStore store, TrainingWindow window,
    TimeProvider timeProvider)
{
    /// <summary>More than any game gives: what the page sends above it is cut.</summary>
    public const int MaximumScore = 20_000;

    private bool TryIdentity(out Guid tenantId, out Guid participantId)
    {
        tenantId = tenantContext.CurrentTenantId?.Value ?? Guid.Empty;
        participantId = Guid.Empty;
        return tenantId != Guid.Empty && Guid.TryParse(actor.UserId, out participantId);
    }

    public async Task<Result<LearningActivities>> GetActivitiesAsync(Guid trackId, CancellationToken token)
    {
        if (!TryIdentity(out var tenantId, out var participantId) || !actor.IsInRole(PlatformRoles.Participant))
            return Failure<LearningActivities>("learning.forbidden", "Acesso não autorizado.");
        var activities = await store.GetActivitiesAsync(tenantId, participantId, trackId, token);
        if (activities is null)
            return Failure<LearningActivities>("learning.track_not_found", "Curso não encontrado para este participante.");
        if (activities.EndsAt is { } endsAt && await window.RefuseUseAsync(endsAt, token) is { } ended)
            return Result<LearningActivities>.Failure(ended);
        return DayOpening.Refusal(activities.OpensOn, timeProvider) is { } closed
            ? Result<LearningActivities>.Failure(closed)
            : Result<LearningActivities>.Success(activities);
    }

    /// <param name="lessonId">
    /// The video the page showed the game in, when the page sends it. A game in the middle of a video is known by the
    /// video's place, so after extras moved the videos a page opened before could name another video's game.
    /// </param>
    public async Task<Result<bool>> SaveOutcomeAsync(Guid trackId, string activityId, string outcome, Guid? lessonId,
        CancellationToken token, int score = 0, int stars = 0, IReadOnlyList<GameAnswer>? answers = null, Guid? gameId = null)
    {
        var activities = await GetActivitiesAsync(trackId, token);
        if (!activities.IsSuccess) return Result<bool>.Failure(activities.Error);
        var activity = Find(activities.Value.Items, activityId, gameId, lessonId);
        if (outcome is not ("completed" or "skipped") || (activity is null && gameId is null))
            return Failure<bool>("learning.activity_invalid", "A atividade ou o resultado informado não é válido.");
        // the game left the day while the page was open, or the place now is of another video
        if (activity is null || (lessonId is Guid shown && activity.LessonId is Guid actual && shown != actual))
            return Failure<bool>("learning.activity.stale", "A lista de atividades mudou. Atualize a página.");
        TryIdentity(out var tenantId, out var participantId);
        // the page sends the points; a skipped game has none, a game of questions no more than its right answers allow,
        // and no game more than the limit
        var completed = outcome == "completed";
        var kept = completed ? Answers(activity.Module, answers) : [];
        var ceiling = Math.Min(MaximumScore, GameScoreCeiling.Of(activity.Module, kept) ?? MaximumScore);
        await store.SaveOutcomeAsync(tenantId, participantId, activities.Value.RevisionId, activity.Id, outcome,
            activity.Module.Id, completed ? Math.Clamp(score, 0, ceiling) : 0, completed ? Math.Clamp(stars, 0, 3) : 0, kept, token);
        return Result<bool>.Success(true);
    }

    /// <summary>Only what the game really asks: a question it has, once, and an alternative that question has.</summary>
    private static IReadOnlyList<GameAnswer> Answers(GameModule module, IReadOnlyList<GameAnswer>? answers)
    {
        if (answers is null) return [];
        int[] options = module.GameType switch
        {
            GamificationGameType.Quiz or GamificationGameType.Scenario => module.Questions.Select(question => question.Options.Count).ToArray(),
            GamificationGameType.SafeOrRisky => (module.Content?.Cards ?? []).Select(_ => 2).ToArray(),
            _ => []
        };
        return answers.Where(answer => answer is not null && answer.Index >= 0 && answer.Index < options.Length)
            .GroupBy(answer => answer.Index)
            .Select(group => group.First())
            .Select(answer => answer with { Chosen = answer.Chosen is int chosen && chosen >= 0 && chosen < options[answer.Index] ? chosen : null })
            .ToArray();
    }

    public async Task<Result<bool>> SaveReactionAsync(Guid trackId, string activityId, bool? liked, CancellationToken token, Guid? gameId = null)
    {
        var activities = await GetActivitiesAsync(trackId, token);
        if (!activities.IsSuccess) return Result<bool>.Failure(activities.Error);
        var activity = Find(activities.Value.Items, activityId, gameId, null);
        if (activity is null) return Failure<bool>("learning.activity_invalid", "A atividade informada não é válida.");
        TryIdentity(out var tenantId, out var participantId);
        await store.SaveReactionAsync(tenantId, participantId, activities.Value.RevisionId, activity.Id, activity.Module.Id, liked, token);
        return Result<bool>.Success(true);
    }

    /// <summary>
    /// The activity the page means. A game is known by its place in the day, and the company may change the day while the
    /// page is open: a page that says which game it showed has the answer kept for that game, wherever it is now.
    /// </summary>
    private static LearningActivity? Find(IReadOnlyList<LearningActivity> items, string activityId, Guid? gameId, Guid? lessonId)
    {
        var named = items.FirstOrDefault(item => item.Id == activityId);
        if (gameId is not Guid game || named?.Module.Id == game) return named;
        return items.FirstOrDefault(item => item.Module.Id == game && item.LessonId == lessonId)
            ?? items.FirstOrDefault(item => item.Module.Id == game);
    }

    private static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
