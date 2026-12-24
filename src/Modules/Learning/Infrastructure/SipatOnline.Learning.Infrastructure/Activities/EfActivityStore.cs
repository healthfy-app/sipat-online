using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Infrastructure.Persistence.Learning;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Infrastructure.Distribution;

namespace SipatOnline.Learning.Infrastructure.Activities;

/// <summary>The games of a day are read from what the day delivered (its snapshot), and the outcomes go in one row per game.</summary>
public sealed class EfActivityStore(PlatformDbContext db, IDeliveredDays days, TimeProvider clock) : IActivityStore
{
    public Task HoldDayAsync(Guid trackId, CancellationToken token) => DayTurn.OfParticipantAsync(db, trackId, token);

    public async Task<LearningActivities?> FindAsync(LearningParticipant participant, Guid trackId, CancellationToken token)
    {
        var tenantId = participant.Tenant.Value;
        if (await days.FindAsync(participant.Tenant, participant.Id, trackId, token) is not { } day) return null;
        var games = await ContentAsync(tenantId, day.RevisionId, token) is { GamificationEnabled: true } content
            ? ActivityList.Of(content, LearningExperience.Of(day).Lessons, await CountingAsync(content, token), await OutcomesAsync(participant, day.RevisionId, token))
            : [];
        return new LearningActivities(day.RevisionId, games, day.Place.OpensOn, day.Training?.EndsAt);
    }

    /// <summary>
    /// What the day delivered; null when it delivered nothing to play. The games are of a plan: a company that came down
    /// from it keeps the days it delivered, without them, and has them back with the plan.
    /// </summary>
    private async Task<LearningContentSnapshot?> ContentAsync(Guid tenantId, Guid revisionId, CancellationToken token)
    {
        var plan = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => item.Plan).SingleAsync(token);
        if (!CompanyCapabilities.Of(plan).Quizzes) return null;
        var snapshot = await db.LearningContentSnapshots.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.RevisionId == revisionId, token);
        if (snapshot is null) return null;
        return JsonSerializer.Deserialize<LearningContentSnapshot>(snapshot.ContentJson, SnapshotJson.Options)
            ?? throw new InvalidOperationException("The published learning snapshot is invalid.");
    }

    private async Task<IReadOnlySet<Guid>> CountingAsync(LearningContentSnapshot content, CancellationToken token)
    {
        var gameIds = content.Modules.Select(item => item.Id).ToArray();
        return (await db.GameModules.AsNoTracking().Where(game => game.CountsForRanking && gameIds.Contains(game.Id))
            .Select(game => game.Id).ToListAsync(token)).ToHashSet();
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
            DO UPDATE SET "Outcome" = CASE WHEN learning."LearningActivityOutcomes"."Outcome" = 'completed' THEN 'completed' ELSE EXCLUDED."Outcome" END,
            "RecordedAt" = CASE WHEN learning."LearningActivityOutcomes"."Outcome" = 'completed' AND EXCLUDED."Score" <= learning."LearningActivityOutcomes"."Score"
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
            VALUES ({participant.Tenant.Value},{participant.Id},{revisionId},{activity.Id},'completed',{clock.GetUtcNow()},0,0,{activity.Module.Id},{liked})
            ON CONFLICT ("TenantId","ParticipantId","RevisionId","ActivityId")
            DO UPDATE SET "Liked" = EXCLUDED."Liked", "Outcome" = 'completed'
            """, token);
}
