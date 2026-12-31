using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Infrastructure.Distribution;

namespace SipatOnline.Learning.Infrastructure.Activities;

/// <summary>The games of a day come from what the day delivered (<see cref="IDeliveredGames"/>), and the outcomes go in one row per game.</summary>
public sealed class EfActivityStore(PlatformDbContext db, IDeliveredDays days, IDeliveredGames games, TimeProvider clock) : IActivityStore
{
    public Task HoldDayAsync(Guid trackId, CancellationToken token) => DayTurn.OfParticipantAsync(db, trackId, token);

    public async Task<LearningActivities?> FindAsync(LearningParticipant participant, Guid trackId, CancellationToken token)
    {
        if (await days.FindAsync(participant.Tenant, participant.Id, trackId, token) is not { } day) return null;
        var items = await games.FindAsync(day, token) is { } delivered
            ? delivered.PlayedIn(day, await OutcomesAsync(participant, day.RevisionId, token))
            : [];
        return new LearningActivities(day.RevisionId, items, day.Place.OpensOn, day.Training?.EndsAt);
    }

    private async Task<IReadOnlyDictionary<string, string>> OutcomesAsync(LearningParticipant participant, Guid revisionId, CancellationToken token) =>
        await db.LearningActivityOutcomes.AsNoTracking()
            .OfCompany(participant.Tenant.Value).Where(item => item.ParticipantId == participant.Id && item.RevisionId == revisionId)
            .ToDictionaryAsync(item => item.ActivityId, item => item.Outcome, token);

    public async Task SaveAttemptAsync(LearningParticipant participant, Guid revisionId, LearningActivity activity, GameAttempt attempt, CancellationToken token)
    {
        var (participantId, tenantId) = (participant.Id, participant.Tenant.Value);
        var now = clock.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."LearningActivityOutcomes" ("TenantId","ParticipantId","RevisionId","ActivityId","Outcome","RecordedAt","Score","Stars","GameModuleId")
            VALUES ({tenantId},{participantId},{revisionId},{activity.Id},{attempt.Outcome},{now},{attempt.Score},{attempt.Stars},{activity.Module.Id})
            ON CONFLICT ("TenantId","ParticipantId","RevisionId","ActivityId")
            DO UPDATE SET "Outcome" = CASE WHEN learning."LearningActivityOutcomes"."Outcome" = {ActivityOutcomes.Completed} THEN {ActivityOutcomes.Completed} ELSE EXCLUDED."Outcome" END,
            "RecordedAt" = CASE WHEN learning."LearningActivityOutcomes"."Outcome" = {ActivityOutcomes.Completed} AND EXCLUDED."Score" <= learning."LearningActivityOutcomes"."Score"
                THEN learning."LearningActivityOutcomes"."RecordedAt" ELSE EXCLUDED."RecordedAt" END,
            "Stars" = CASE WHEN EXCLUDED."Score" > learning."LearningActivityOutcomes"."Score" THEN EXCLUDED."Stars"
                ELSE GREATEST(learning."LearningActivityOutcomes"."Stars", EXCLUDED."Stars") END,
            "Score" = GREATEST(learning."LearningActivityOutcomes"."Score", EXCLUDED."Score"),
            "GameModuleId" = EXCLUDED."GameModuleId"
            """, token);
        if (attempt.Answers.Count == 0) return;
        // the first answer to each question stays: a second try of the game changes nothing here
        var questions = attempt.Answers.Select(answer => answer.Question).ToArray();
        var correct = attempt.Answers.Select(answer => answer.Correct).ToArray();
        var chosen = attempt.Answers.Select(answer => answer.Chosen ?? -1).ToArray();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."GameQuestionAnswers" ("TenantId","ParticipantId","GameModuleId","QuestionIndex","Correct","Chosen","AnsweredAt")
            SELECT {tenantId},{participantId},{activity.Module.Id}, answer.question, answer.correct, NULLIF(answer.chosen, -1), {now}
            FROM unnest({questions}, {correct}, {chosen}) AS answer(question, correct, chosen)
            ON CONFLICT DO NOTHING
            """, token);
    }

    // the question comes on the result screen, so the game was finished: a row that is not there yet is made as completed
    public Task SaveReactionAsync(LearningParticipant participant, Guid revisionId, LearningActivity activity, bool? liked, CancellationToken token) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."LearningActivityOutcomes" ("TenantId","ParticipantId","RevisionId","ActivityId","Outcome","RecordedAt","Score","Stars","GameModuleId","Liked")
            VALUES ({participant.Tenant.Value},{participant.Id},{revisionId},{activity.Id},{ActivityOutcomes.Completed},{clock.GetUtcNow()},0,0,{activity.Module.Id},{liked})
            ON CONFLICT ("TenantId","ParticipantId","RevisionId","ActivityId")
            DO UPDATE SET "Liked" = EXCLUDED."Liked", "Outcome" = {ActivityOutcomes.Completed}
            """, token);
}
