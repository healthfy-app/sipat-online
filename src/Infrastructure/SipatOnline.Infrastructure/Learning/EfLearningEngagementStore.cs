using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Identity;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Data;

namespace SipatOnline.Infrastructure.Learning;

public sealed class EfLearningEngagementStore(PlatformDbContext db, ILearningStore learning, TimeProvider clock,
    IHostEnvironment environment, ILogger<EfLearningEngagementStore> logger, CertificateArchiveSignal archiveSignal)
    : ILearningEngagementStore
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<LearningActivities?> GetActivitiesAsync(Guid tenantId, Guid participantId, Guid trackId, CancellationToken token)
    {
        var experience = await learning.GetAssignedExperienceAsync(new TenantId(tenantId), participantId, trackId, token);
        if (experience is null) return null;
        var track = await db.LearningTracks.AsNoTracking().SingleAsync(item => item.TenantId == tenantId && item.Id == trackId, token);
        var revisionId = track.CurrentRevisionId!.Value;
        var endsAt = experience.Track.SipatEndsAt;
        // the games are of a plan: a company that came down from it keeps the days it delivered, without them, and has
        // them back with the plan
        var plan = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId).Select(item => item.Plan).SingleAsync(token);
        if (!CompanyCapabilities.Of(plan).Quizzes) return new LearningActivities(revisionId, [], track.OpensOn, endsAt);
        var snapshot = await db.LearningContentSnapshots.AsNoTracking()
            .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.RevisionId == revisionId, token);
        if (snapshot is null) return new LearningActivities(revisionId, [], track.OpensOn, endsAt);
        var content = JsonSerializer.Deserialize<LearningContentSnapshot>(snapshot.ContentJson, JsonOptions)
            ?? throw new InvalidOperationException("The published learning snapshot is invalid.");
        if (!content.GamificationEnabled) return new LearningActivities(revisionId, [], track.OpensOn, endsAt);
        var outcomes = await db.LearningActivityOutcomes.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId && item.RevisionId == revisionId)
            .ToDictionaryAsync(item => item.ActivityId, item => item.Outcome, token);
        // whether a game counts is read as it is now, not as it was when the training went out: the ranking follows the game's own mark
        var gameIds = content.Modules.Select(item => item.Id).ToArray();
        var counting = (await db.GameModules.AsNoTracking().Where(game => game.CountsForRanking && gameIds.Contains(game.Id))
            .Select(game => game.Id).ToListAsync(token)).ToHashSet();
        var modules = content.Modules.ToDictionary(item => item.Id, item => item with { CountsForRanking = counting.Contains(item.Id) });
        var hasExtras = experience.Lessons.Any(lesson => lesson.IsBonus);
        var activities = new List<LearningActivity>();
        foreach (var (placement, index) in content.Placements.Select((item, index) => (item, index)))
        {
            var id = $"placement-{index}";
            // an extra is never watched for progress, so a game placed after it is due after the last house video before it
            var afterVideoCount = !hasExtras ? placement.AfterVideoCount : experience.Lessons
                .Where(lesson => !lesson.IsBonus && lesson.Position <= placement.AfterVideoCount)
                .Select(lesson => lesson.Position)
                .DefaultIfEmpty(0)
                .Max();
            activities.Add(new LearningActivity(id, modules[placement.ModuleId],
                afterVideoCount, null, null, outcomes.GetValueOrDefault(id)));
        }
        for (var index = 0; index < content.Videos.Count && index < experience.Lessons.Count; index++)
        {
            var lesson = experience.Lessons[index];
            foreach (var (checkpoint, checkpointIndex) in content.Videos[index].Checkpoints.Select((item, current) => (item, current)))
            {
                var id = $"checkpoint-{index}-{checkpointIndex}";
                activities.Add(new LearningActivity(id, modules[checkpoint.ModuleId], index,
                    lesson.Id, checkpoint.TimeMilliseconds, outcomes.GetValueOrDefault(id)));
            }
        }
        return new LearningActivities(revisionId, activities, track.OpensOn, endsAt);
    }

    public async Task SaveOutcomeAsync(Guid tenantId, Guid participantId, Guid revisionId, string activityId, string outcome,
        Guid gameModuleId, int score, int stars, IReadOnlyList<GameAnswer> answers, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."LearningActivityOutcomes" ("TenantId","ParticipantId","RevisionId","ActivityId","Outcome","RecordedAt","Score","Stars","GameModuleId")
            VALUES ({tenantId},{participantId},{revisionId},{activityId},{outcome},{now},{score},{stars},{gameModuleId})
            ON CONFLICT ("TenantId","ParticipantId","RevisionId","ActivityId")
            DO UPDATE SET "Outcome" = CASE WHEN learning."LearningActivityOutcomes"."Outcome" = 'completed' THEN 'completed' ELSE EXCLUDED."Outcome" END,
            "RecordedAt" = CASE WHEN learning."LearningActivityOutcomes"."Outcome" = 'completed' AND EXCLUDED."Score" <= learning."LearningActivityOutcomes"."Score"
                THEN learning."LearningActivityOutcomes"."RecordedAt" ELSE EXCLUDED."RecordedAt" END,
            "Stars" = CASE WHEN EXCLUDED."Score" > learning."LearningActivityOutcomes"."Score" THEN EXCLUDED."Stars"
                ELSE GREATEST(learning."LearningActivityOutcomes"."Stars", EXCLUDED."Stars") END,
            "Score" = GREATEST(learning."LearningActivityOutcomes"."Score", EXCLUDED."Score"),
            "GameModuleId" = EXCLUDED."GameModuleId"
            """, token);
        if (answers.Count == 0) return;
        // the first answer to each question stays: a second try of the game changes nothing here
        var questions = answers.Select(answer => answer.Index).ToArray();
        var correct = answers.Select(answer => answer.Correct).ToArray();
        var chosen = answers.Select(answer => answer.Chosen ?? -1).ToArray();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."GameQuestionAnswers" ("TenantId","ParticipantId","GameModuleId","QuestionIndex","Correct","Chosen","AnsweredAt")
            SELECT {tenantId},{participantId},{gameModuleId}, answer.question, answer.correct, NULLIF(answer.chosen, -1), {now}
            FROM unnest({questions}, {correct}, {chosen}) AS answer(question, correct, chosen)
            ON CONFLICT DO NOTHING
            """, token);
    }

    // the question comes on the result screen, so the game was finished: a row that is not there yet is made as completed
    public Task SaveReactionAsync(Guid tenantId, Guid participantId, Guid revisionId, string activityId, Guid gameModuleId, bool? liked, CancellationToken token) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."LearningActivityOutcomes" ("TenantId","ParticipantId","RevisionId","ActivityId","Outcome","RecordedAt","Score","Stars","GameModuleId","Liked")
            VALUES ({tenantId},{participantId},{revisionId},{activityId},'completed',{clock.GetUtcNow()},0,0,{gameModuleId},{liked})
            ON CONFLICT ("TenantId","ParticipantId","RevisionId","ActivityId")
            DO UPDATE SET "Liked" = EXCLUDED."Liked", "Outcome" = 'completed'
            """, token);

    public async Task<IReadOnlyList<CertificateCandidate>> GetCertificateCandidatesAsync(Guid tenantId, Guid participantId, CancellationToken token)
    {
        var assignments = await db.LearningAssignments.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId && item.RevokedAt == null)
            .Select(item => item.TrackId).ToArrayAsync(token);
        var tracks = await db.LearningTracks.AsNoTracking()
            .OfCompany(tenantId).Where(item => assignments.Contains(item.Id)).ToListAsync(token);
        var issued = await db.ParticipationCertificates.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.ParticipantId == participantId).ToListAsync(token);
        var user = await db.Users.AsNoTracking().SingleAsync(item => item.TenantId == tenantId && item.Id == participantId, token);
        // only the name and the certificate logo: the portal logo and banner are not needed here
        var tenant = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId)
            .Select(item => new { item.Name, item.Plan, item.CertificateLogoData, item.CertificateLogoContentType, item.CertificateTemplateId })
            .SingleAsync(token);
        // every plan gets the standard certificate; the company's logo on it (the personalized certificate) is Ouro and above
        var personalized = Enum.IsDefined(typeof(CompanyPlan), tenant.Plan) &&
            CompanyCapabilities.For((CompanyPlan)tenant.Plan).CustomCertificate;
        var companyLogo = personalized &&
            tenant.CertificateLogoData is not null && tenant.CertificateLogoContentType is not null
                ? new CertificateLogo(tenant.CertificateLogoData, tenant.CertificateLogoContentType)
                : null;
        // everything the loop needs, loaded once instead of once per Day
        var experiences = (await learning.ListAssignedExperiencesAsync(new TenantId(tenantId), participantId, BuildingBlocks.Application.Plans.TrainingFreeze.None, token))
            .GroupBy(item => item.Track.Id)
            .ToDictionary(group => group.Key, group => group.First());
        var revisionIds = tracks.Where(item => item.CurrentRevisionId is not null)
            .Select(item => item.CurrentRevisionId!.Value).Distinct().ToArray();
        var lessonsByRevision = (await db.LearningLessons.AsNoTracking()
                .OfCompany(tenantId).Where(item => revisionIds.Contains(item.RevisionId))
                .Select(item => new { item.RevisionId, item.DurationMilliseconds, item.ProviderAssetReference, item.IsBonus })
                .ToListAsync(token))
            .ToLookup(item => item.RevisionId);
        var sipatIds = tracks.Select(item => item.SipatEventId).Distinct().ToArray();
        var sipats = await db.SipatEvents.AsNoTracking()
            .OfCompany(tenantId).Where(item => sipatIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, token);
        var result = new List<CertificateCandidate>();
        foreach (var group in tracks.GroupBy(item => item.SipatEventId))
        {
            var sipat = sipats[group.Key];
            var existing = issued.SingleOrDefault(item => item.SipatEventId == sipat.Id);
            // a draft or cancelled SIPAT has nothing to certify, unless a certificate was already issued for it
            if (existing is null && sipat.Status != SipatEventStatus.Published) continue;
            var basis = new List<string>();
            var completed = 0;
            long duration = 0;
            var demonstration = environment.IsDevelopment();
            foreach (var track in group)
            {
                var experience = experiences.GetValueOrDefault(track.Id);
                var lessons = track.CurrentRevisionId is Guid revisionId ? lessonsByRevision[revisionId].ToArray() : [];
                // extras never count: neither their duration nor whether they were watched
                duration += lessons.Where(item => !item.IsBonus).Sum(item => item.DurationMilliseconds);
                demonstration |= lessons.Any(item => item.ProviderAssetReference.StartsWith("development:", StringComparison.Ordinal));
                var counted = experience?.Lessons.Where(item => !item.IsBonus).ToArray() ?? [];
                if (counted.Length > 0 && counted.All(item => item.IsCompleted)) completed++;
                basis.Add($"{track.Id:D}:{track.CurrentRevisionId:D}");
            }
            var certificate = existing is null
                ? new ParticipationCertificate(Guid.Empty, tenantId, participantId, sipat.Id, user.DisplayName,
                    tenant.Name, sipat.Title, sipat.StartsAt, sipat.EndsAt, duration, default, demonstration, string.Join(";", basis.Order()),
                    companyLogo, personalized ? tenant.CertificateTemplateId : null,
                    // the contents of the training, in the order the participant saw them
                    Courses: group.OrderBy(item => item.DayPosition ?? int.MaxValue).ThenBy(item => item.DayDate)
                        .ThenBy(item => item.CoursePosition ?? int.MaxValue).ThenBy(item => item.Title, StringComparer.Ordinal)
                        .Select(item => item.Title.Trim()).Where(title => title.Length > 0).Distinct().ToArray())
                : Deserialize(existing);
            result.Add(new CertificateCandidate(certificate, group.Count(), completed,
                group.Any() && completed == group.Count() && duration > 0 && sipat.Status == SipatEventStatus.Published));
        }
        foreach (var historical in issued.Where(item => result.All(candidate => candidate.Snapshot.SipatEventId != item.SipatEventId)))
            result.Add(new CertificateCandidate(Deserialize(historical), 0, 0, false));
        return result;
    }

    public async Task<Result<ParticipationCertificate>> IssueAsync(ParticipationCertificate certificate, CancellationToken token)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
            try
            {
                var candidates = await GetCertificateCandidatesAsync(certificate.TenantId, certificate.ParticipantId, token);
                var candidate = candidates.SingleOrDefault(item => item.Snapshot.SipatEventId == certificate.SipatEventId);
                if (candidate is null || (!candidate.IsEligible && candidate.Snapshot.IssuedAt == default))
                    return Result<ParticipationCertificate>.Failure(new DomainError("learning.certificate_pending",
                        "A situação dos cursos ou da logo mudou. Atualize a página antes de emitir o certificado."));
                if (candidate.Snapshot.IssuedAt != default) return Result<ParticipationCertificate>.Success(candidate.Snapshot);
                var snapshot = candidate.Snapshot with { Id = certificate.Id, IssuedAt = certificate.IssuedAt };
                var json = JsonSerializer.Serialize(snapshot, JsonOptions);
                var title = snapshot.EventTitle.Length > 200 ? snapshot.EventTitle[..200] : snapshot.EventTitle;
                await db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO learning."ParticipationCertificates" ("Id","TenantId","ParticipantId","SipatEventId","SnapshotJson","IssuedAt","EventTitle","IsDemonstration")
                    VALUES ({snapshot.Id},{snapshot.TenantId},{snapshot.ParticipantId},{snapshot.SipatEventId},{json},{snapshot.IssuedAt},{title},{snapshot.IsDemonstration})
                    ON CONFLICT ("TenantId","ParticipantId","SipatEventId") DO NOTHING
                    """, token);
                var issued = Deserialize(await db.ParticipationCertificates.AsNoTracking().SingleAsync(item =>
                    item.TenantId == snapshot.TenantId && item.ParticipantId == snapshot.ParticipantId && item.SipatEventId == snapshot.SipatEventId, token));
                await transaction.CommitAsync(token);
                // the PDF goes to the archive now, not at the archive's next round
                archiveSignal.Notify();
                return Result<ParticipationCertificate>.Success(issued);
            }
            catch (PostgresException failure) when (failure.SqlState is PostgresErrorCodes.SerializationFailure or PostgresErrorCodes.DeadlockDetected)
            {
                logger.LogWarning(failure, "Certificate issuance conflict for participant {ParticipantId}, attempt {Attempt}",
                    certificate.ParticipantId, attempt + 1);
            }
        }
        return Result<ParticipationCertificate>.Failure(new DomainError("learning.certificate_busy",
            "Outra atualização está em andamento. Aguarde um momento e tente emitir novamente."));
    }

    public async Task<IReadOnlyList<PendingCertificate>> ListPendingCertificatesAsync(int limit, CancellationToken token)
    {
        var published = nameof(LearningTrackRevisionStatus.Published);
        // one row per content a person has, of a published training they have no certificate of; the same rule as
        // GetCertificateCandidatesAsync: every video of the current version, extras apart, watched to the end
        var rows = await (
            from assignment in db.LearningAssignments.AsNoTracking()
            where assignment.RevokedAt == null
            join track in db.LearningTracks.AsNoTracking()
                on new { assignment.TenantId, Id = assignment.TrackId } equals new { track.TenantId, track.Id }
            join sipat in db.SipatEvents.AsNoTracking()
                on new { track.TenantId, Id = track.SipatEventId } equals new { sipat.TenantId, sipat.Id }
            where sipat.Status == SipatEventStatus.Published
            where db.Users.Any(user => user.TenantId == assignment.TenantId && user.Id == assignment.ParticipantId)
            where !db.ParticipationCertificates.Any(certificate => certificate.TenantId == assignment.TenantId &&
                certificate.ParticipantId == assignment.ParticipantId && certificate.SipatEventId == track.SipatEventId)
            select new
            {
                assignment.TenantId,
                assignment.ParticipantId,
                track.SipatEventId,
                RevisionPublished = db.LearningTrackRevisions.Any(revision => revision.Id == track.CurrentRevisionId &&
                    revision.TrackId == track.Id && revision.Status == published),
                Total = db.LearningLessons.Count(lesson => lesson.TenantId == track.TenantId &&
                    lesson.RevisionId == track.CurrentRevisionId && !lesson.IsBonus),
                Duration = db.LearningLessons.Where(lesson => lesson.TenantId == track.TenantId &&
                    lesson.RevisionId == track.CurrentRevisionId && !lesson.IsBonus)
                    .Sum(lesson => (long?)lesson.DurationMilliseconds) ?? 0,
                Watched = db.LearningProgress.Count(progress => progress.TenantId == track.TenantId &&
                    progress.ParticipantId == assignment.ParticipantId && progress.RevisionId == track.CurrentRevisionId &&
                    progress.CompletedAt != null && db.LearningLessons.Any(lesson =>
                        lesson.Id == progress.LessonId && lesson.RevisionId == progress.RevisionId && !lesson.IsBonus)),
                LastWatched = db.LearningProgress.Where(progress => progress.TenantId == track.TenantId &&
                    progress.ParticipantId == assignment.ParticipantId && progress.RevisionId == track.CurrentRevisionId &&
                    progress.CompletedAt != null).Max(progress => progress.CompletedAt)
            }).ToListAsync(token);

        return rows
            .GroupBy(row => (row.TenantId, row.ParticipantId, row.SipatEventId))
            .Where(group => group.All(row => row.RevisionPublished && row.Total > 0 && row.Watched >= row.Total) &&
                group.Sum(row => row.Duration) > 0)
            .Select(group => new PendingCertificate(group.Key.TenantId, group.Key.ParticipantId, group.Key.SipatEventId,
                group.Max(row => row.LastWatched) ?? clock.GetUtcNow()))
            .OrderBy(item => item.CompletedAt)
            .Take(limit)
            .ToArray();
    }

    public async Task<ParticipationCertificate?> FindCertificateAsync(Guid tenantId, Guid participantId, Guid certificateId, PeopleScope? others, CancellationToken token)
    {
        var entity = await db.ParticipationCertificates.AsNoTracking().SingleOrDefaultAsync(item => item.Id == certificateId && item.TenantId == tenantId, token);
        if (entity is null) return null;
        // a certificate goes with the person: whoever reaches them now reads it
        if (entity.ParticipantId != participantId && (others is null || (!others.IsEveryone &&
            !await db.Users.OfCompany(tenantId).Where(user => user.Id == entity.ParticipantId).Within(others).AnyAsync(token))))
            return null;
        var certificate = Deserialize(entity);
        var issued = await CertificateTemplates.FindAsync(db, tenantId, certificate.TemplateId, token);
        var template = await CertificateTemplates.CompleteAsync(db, tenantId, issued, token);
        return certificate with { Template = template, PicturesCompleted = template != issued };
    }

    private static ParticipationCertificate Deserialize(ParticipationCertificateEntity entity) => Deserialize(entity.SnapshotJson);

    internal static ParticipationCertificate Deserialize(string snapshotJson) =>
        JsonSerializer.Deserialize<ParticipationCertificate>(snapshotJson, JsonOptions)
            ?? throw new InvalidOperationException("The stored certificate snapshot is invalid.");
}
