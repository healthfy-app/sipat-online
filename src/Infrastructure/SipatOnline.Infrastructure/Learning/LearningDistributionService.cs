using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

public sealed record DistributionEvent(Guid Id, string Title);
public sealed record DistributionCourse(Guid TrackId, Guid? SourceCourseId, string Title, Guid SipatEventId);
/// <param name="Over">The training is over: the days somebody started stayed as they were.</param>
public sealed record ProgramApplication(int Days, int Created, int Updated, int Kept, bool Over = false);
public sealed record CompanyLearningCatalog(IReadOnlyList<DistributionEvent> Events, IReadOnlyList<DistributionCourse> Courses);

/// <summary>Where a person was before a change of unit or sector.</summary>
public sealed record PlacementBefore(Guid ParticipantId, Guid? UnitId, Guid? SectorId);

/// <summary>What a change of place or of audience did: days given, days taken back, and the trainings someone received.</summary>
public sealed record AssignmentSync(int Added, int Removed, IReadOnlyList<string> ReceivedTrainings)
{
    public static AssignmentSync Nothing { get; } = new(0, 0, []);
}

public sealed class LearningDistributionService(PlatformDbContext db, ICurrentActor actor, ITenantContext context,
    IPlatformCourseCatalogStore catalog, IGameModuleStore modules, ILearningStore learning,
    ISipatProgramStore programs, IAuditTrail audit, TimeProvider clock)
{
    private bool Authorized => actor.IsInRole(PlatformRoles.PlatformOperator) && context.CurrentTenantId is null;

    public async Task<Result<CompanyLearningCatalog>> GetAsync(Guid tenantId, CancellationToken token)
    {
        if (!Authorized) return Failure<CompanyLearningCatalog>("learning.forbidden", "Acesso restrito à operação.");
        if (!await db.Tenants.AnyAsync(item => item.Id == tenantId && item.IsActive, token))
            return Failure<CompanyLearningCatalog>("learning.company_not_found", "Empresa não encontrada.");
        var events = await db.SipatEvents.AsNoTracking().Where(item => item.TenantId == tenantId && item.Status == SipatEventStatus.Published)
            .OrderBy(item => item.Title).Select(item => new DistributionEvent(item.Id, item.Title)).ToArrayAsync(token);
        var courses = await db.LearningTracks.AsNoTracking().Where(item => item.TenantId == tenantId)
            .OrderBy(item => item.Title).Select(item => new DistributionCourse(item.Id, item.SourceCourseId, item.Title, item.SipatEventId)).ToArrayAsync(token);
        return Result<CompanyLearningCatalog>.Success(new(events, courses));
    }

    public async Task<Result<Guid>> DistributeAsync(Guid tenantId, Guid sipatId, Guid courseId, CancellationToken token)
    {
        var access = await GetAsync(tenantId, token);
        if (!access.IsSuccess) return Result<Guid>.Failure(access.Error);
        if (!access.Value.Events.Any(item => item.Id == sipatId))
            return Failure<Guid>("learning.sipat_not_found", "Escolha um treinamento publicado desta empresa.");
        var existing = access.Value.Courses.SingleOrDefault(item => item.SipatEventId == sipatId && item.SourceCourseId == courseId);
        var course = await catalog.FindCourseAsync(courseId, token);
        if (existing is not null)
        {
            // delivered before: only extras added or taken out since then reach it, and only when that is safe
            if (course is not null && course.Status == PlatformCourseStatus.Published && HasHouseVideo(course.Videos))
            {
                var track = await db.LearningTracks.SingleAsync(item => item.Id == existing.TrackId && item.TenantId == tenantId, token);
                if (track.CurrentRevisionId is Guid revisionId)
                {
                    await using var transaction = await db.Database.BeginTransactionAsync(token);
                    if (await MergeBonusLessonsAsync(track, revisionId, course, token))
                    {
                        await audit.WriteAsync(new AuditRecord(actor.UserId!, new TenantId(tenantId), "learning.course.extras_updated",
                            "learning_track", track.Id.ToString("D"), clock.GetUtcNow()), token);
                        await db.SaveChangesAsync(token);
                        await transaction.CommitAsync(token);
                    }
                }
            }
            return Result<Guid>.Success(existing.TrackId);
        }
        // extras never count, so a course made only of extras would have nothing to complete
        if (course is null || course.Status != PlatformCourseStatus.Published || !HasHouseVideo(course.Videos))
            return Failure<Guid>("learning.course_invalid", "Escolha um curso publicado com vídeos.");
        return await CreateTrackFromCourseAsync(tenantId, sipatId, course, token);
    }

    /// <summary>Creates the company's track from a course, whether it comes from the catalog or was built for a program day.</summary>
    private async Task<Result<Guid>> CreateTrackFromCourseAsync(Guid tenantId, Guid sipatId, PlatformCourse course, CancellationToken token)
    {
        var snapshot = await CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return Result<Guid>.Failure(snapshot.Error);
        var now = clock.GetUtcNow();
        var tenant = new TenantId(tenantId);
        var track = LearningTrack.Create(tenant, sipatId, course.Title, course.Description, now);
        if (!track.IsSuccess) return Result<Guid>.Failure(track.Error);
        var revision = LearningTrackRevision.CreateDraft(track.Value.Id, tenant, 1, now).Value;
        var sectionByVideo = SectionTitles(course);
        foreach (var video in course.Videos)
        {
            var lesson = revision.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, IsBonus(video));
            if (!lesson.IsSuccess) return Result<Guid>.Failure(lesson.Error);
        }
        var published = revision.Publish(now);
        if (!published.IsSuccess) return Result<Guid>.Failure(published.Error);
        var trackPublished = track.Value.PublishRevision(revision);
        if (!trackPublished.IsSuccess) return Result<Guid>.Failure(trackPublished.Error);
        // a SIPAT delivered day by day holds one transaction for all its days: this track joins it
        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(token) : null;
        await learning.CreateTrackAsync(track.Value, revision, token);
        db.LearningTracks.Local.Single(item => item.Id == track.Value.Id).SourceCourseId = course.Id;
        db.LearningLessons.AddRange(revision.Lessons.Select(item => new LearningLessonEntity
        {
            Id = item.Id,
            TenantId = tenantId,
            TrackId = track.Value.Id,
            RevisionId = revision.Id,
            Title = item.Title,
            Description = item.Description,
            Position = item.Position,
            ProviderAssetReference = item.ProviderAssetReference,
            DurationMilliseconds = item.DurationMilliseconds,
            IsBonus = item.IsBonus,
            // lessons follow the course's videos one to one, so the position finds the video (an extra's reference is no id)
            SectionTitle = sectionByVideo.GetValueOrDefault(course.Videos[item.Position - 1].Id)
        }));
        var cover = await catalog.GetCoverAsync(course.Id, token);
        db.LearningContentSnapshots.Add(new LearningContentSnapshotEntity
        {
            RevisionId = revision.Id,
            TenantId = tenantId,
            SourceCourseId = course.Id,
            ContentJson = JsonSerializer.Serialize(snapshot.Value, EfLearningEngagementStore.JsonOptions),
            CoverData = cover?.Data,
            CoverContentType = cover?.ContentType
        });
        // only the people the training is for: the units and sectors marked on it, or the whole company
        var audience = (await TrainingAudienceService.OfAsync(db, tenantId, [sipatId], token))[sipatId];
        foreach (var person in await ActiveParticipantsAsync(tenantId, null, token))
        {
            if (audience.Includes(person.UnitId, person.SectorId))
                await learning.AddAssignmentAsync(LearningAssignment.Create(tenant, track.Value.Id, person.Id, now).Value, token);
        }
        await audit.WriteAsync(new AuditRecord(actor.UserId!, tenant, "learning.course.distributed",
            "learning_track", track.Value.Id.ToString("D"), now), token);
        await db.SaveChangesAsync(token);
        if (transaction is not null) await transaction.CommitAsync(token);
        return Result<Guid>.Success(track.Value.Id);
    }

    /// <summary>
    /// Applies a whole program to a company's SIPAT: each day becomes one track made of the videos picked for
    /// it, with the day's games delivered after the last video. Applying again is safe: every day takes the program's
    /// current content, and in a day with progress nothing anyone did is lost.
    /// </summary>
    public async Task<Result<ProgramApplication>> ApplyProgramAsync(Guid tenantId, Guid sipatId, Guid programId, CancellationToken token)
    {
        var access = await GetAsync(tenantId, token);
        if (!access.IsSuccess) return Result<ProgramApplication>.Failure(access.Error);
        var program = await programs.FindAsync(programId, token);
        if (program is null) return Failure<ProgramApplication>("learning.program_not_found", "O programa não foi encontrado.");
        if (!access.Value.Events.Any(item => item.Id == sipatId))
            return Failure<ProgramApplication>("learning.sipat_not_found", "Escolha um treinamento publicado desta empresa.");
        return await ApplyDaysAsync(tenantId, sipatId, program.Days, programId, "learning.program.applied", "sipat_program", token);
    }

    /// <summary>
    /// Delivers the days of a SIPAT (the company's own plan, or a program applied to it): each day becomes a track with
    /// its videos, and each game of the day opens after the video the editor put it after (a program, with no training
    /// behind it, has no such place: after the day's last video). Safe to repeat: each day is brought to what it has now.
    /// </summary>
    public async Task<Result<ProgramApplication>> ApplyDaysAsync(Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days,
        Guid auditSubjectId, string auditAction, string auditSubjectType, CancellationToken token, Guid? contentCourseId = null)
    {
        // build and check every day before touching anything, so a SIPAT is never delivered halfway
        var now = clock.GetUtcNow();
        // the games in the middle of each video: the training's own, or (a program, with no training) the models'
        var fromModels = contentCourseId is null
            ? await TrainingCheckpoints.FromModelsAsync(db, days.SelectMany(day => day.VideoIds ?? []).Distinct().ToArray(), token)
            : null;
        // where the video editor put each game of the training: after which of its videos (none: before the first one)
        var gamePlaces = new List<(Guid ModuleId, Guid? AfterVideoId)>();
        if (contentCourseId is { } placedIn)
        {
            var trainingVideos = await db.PlatformCourseVideoLinks.AsNoTracking().Where(link => link.CourseId == placedIn)
                .OrderBy(link => link.Position).Select(link => link.VideoId).ToListAsync(token);
            var links = await db.PlatformCourseModuleLinks.AsNoTracking().Where(link => link.CourseId == placedIn)
                .OrderBy(link => link.AfterVideoCount).ThenBy(link => link.Order).ToListAsync(token);
            foreach (var link in links)
                gamePlaces.Add((link.ModuleId, link.AfterVideoCount >= 1 && link.AfterVideoCount <= trainingVideos.Count
                    ? trainingVideos[link.AfterVideoCount - 1] : null));
        }
        var courses = new List<PlatformCourse>(days.Count);
        foreach (var day in days)
        {
            var isFirstDay = courses.Count == 0;
            // programs saved before days held videos come back without lists: say what to do instead of failing
            if (day.VideoIds is null || day.VideoIds.Count == 0)
                return Failure<ProgramApplication>("learning.program_day_empty", $"O dia \"{day.Title}\" não tem vídeos. Abra o treinamento em Treinamentos, escolha um assunto para cada dia e salve.");
            var videos = new List<PlatformCourseVideo>(day.VideoIds.Count);
            foreach (var videoId in day.VideoIds)
            {
                var video = await catalog.FindVideoAsync(videoId, token);
                if (video is null)
                    return Failure<ProgramApplication>("learning.program_video_invalid", $"Um vídeo do dia \"{day.Title}\" não existe mais. Revise o programa.");
                var checkpoints = contentCourseId is { } courseId
                    ? await TrainingCheckpoints.InAsync(db, courseId, videoId, token)
                    : fromModels!.GetValueOrDefault(videoId) ?? [];
                videos.Add(video with { Checkpoints = checkpoints });
            }
            if (!HasHouseVideo(videos))
                return Failure<ProgramApplication>("learning.program_day_empty", $"O dia \"{day.Title}\" não tem vídeos. Abra o treinamento em Treinamentos, escolha um assunto para cada dia e salve.");
            // a game opens after the video of this day it was put after; one with no place here comes after the last video
            int AfterVideoCount(Guid gameId)
            {
                foreach (var place in gamePlaces.Where(place => place.ModuleId == gameId))
                {
                    if (place.AfterVideoId is not { } videoId)
                    {
                        if (isFirstDay) return 0;
                        continue;
                    }
                    for (var at = 0; at < day.VideoIds.Count; at++)
                        if (day.VideoIds[at] == videoId) return at + 1;
                }
                return videos.Count;
            }
            var placements = (day.GameIds ?? []).Select(gameId => new CourseModulePlacement(gameId, AfterVideoCount(gameId))).ToArray();
            var course = new PlatformCourse(day.Id, day.Title, day.Subject, now, PlatformCourseStatus.Published, true, videos, placements);
            var snapshot = await CreateSnapshotAsync(course, token);
            if (!snapshot.IsSuccess) return Result<ProgramApplication>.Failure(snapshot.Error);
            courses.Add(course);
        }

        // and deliver every day in one transaction: a day that fails takes back the ones before it
        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(token) : null;
        var delivered = await DeliverDaysAsync(tenantId, sipatId, days, courses, auditSubjectId, auditAction, auditSubjectType, token);
        if (transaction is null) return delivered;
        if (delivered.IsSuccess)
        {
            await transaction.CommitAsync(token);
            return delivered;
        }
        await transaction.RollbackAsync(token);
        // what was saved is gone, so nothing tracked may claim it was
        db.ChangeTracker.Clear();
        return delivered;
    }

    private async Task<Result<ProgramApplication>> DeliverDaysAsync(Guid tenantId, Guid sipatId, IReadOnlyList<ProgramDay> days,
        List<PlatformCourse> courses, Guid auditSubjectId, string auditAction, string auditSubjectType, CancellationToken token)
    {
        int created = 0, updated = 0, kept = 0;
        var now = clock.GetUtcNow();
        var over = await db.SipatEvents.AnyAsync(item => item.Id == sipatId && item.TenantId == tenantId && item.EndsAt <= now, token);
        for (var index = 0; index < courses.Count; index++)
        {
            var course = courses[index];
            var day = days[index];
            var track = await db.LearningTracks.SingleOrDefaultAsync(
                item => item.TenantId == tenantId && item.SipatEventId == sipatId && item.SourceCourseId == course.Id, token);
            if (track is null)
            {
                var trackId = await CreateTrackFromCourseAsync(tenantId, sipatId, course, token);
                if (!trackId.IsSuccess) return Result<ProgramApplication>.Failure(trackId.Error);
                track = await db.LearningTracks.SingleAsync(item => item.Id == trackId.Value && item.TenantId == tenantId, token);
                created++;
            }
            else if (await RefreshDayTrackAsync(track, course, over, token)) updated++;
            else kept++;

            track.DayTitle = day.Title;
            track.DayPosition = index + 1;
            track.CoursePosition = 1;
            track.DayDate = day.Date;
        }

        await SetOpeningAsync(tenantId, sipatId, token);
        await db.SaveChangesAsync(token);
        // people who joined after the SIPAT was first delivered get its days now
        await EnsureAssignmentsAsync(tenantId, onlyParticipantId: null, token);
        await audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", new TenantId(tenantId), auditAction,
            auditSubjectType, auditSubjectId.ToString("D"), clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        return Result<ProgramApplication>.Success(new ProgramApplication(courses.Count, created, updated, kept, over));
    }

    /// <summary>
    /// When each day of the training opens: on its own date, where the training says so (a day without one is open); all
    /// of them at once where it does not. A day taken out of the training, still with who had it, follows the same.
    /// </summary>
    private async Task SetOpeningAsync(Guid tenantId, Guid sipatId, CancellationToken token)
    {
        var byDay = await db.SipatEvents.AnyAsync(sipat => sipat.Id == sipatId && sipat.TenantId == tenantId &&
            db.PlatformCourses.Any(course => course.Id == sipat.CourseId && course.OpensByDay), token);
        foreach (var track in await db.LearningTracks.Where(item => item.TenantId == tenantId && item.SipatEventId == sipatId).ToListAsync(token))
            track.OpensOn = byDay ? track.DayDate : null;
    }

    /// <summary>
    /// Gives the active participants of a company (or one of them) the days of the trainings that are live and are for
    /// them, where they do not have them yet. Days are delivered when a training is published, so people who arrive later
    /// — a new hire, an import after the publication — are caught up here. A day taken away on purpose (revoked) is not
    /// given back.
    /// </summary>
    public async Task<int> EnsureAssignmentsAsync(Guid tenantId, Guid? onlyParticipantId, CancellationToken token) =>
        (await DeliverAsync(tenantId, onlyParticipantId is Guid one ? [one] : null, null, token)).Count;

    /// <summary>The same, for the people just created (an import): only they are looked at.</summary>
    public async Task<int> EnsureAssignmentsAsync(Guid tenantId, IReadOnlyCollection<Guid> participantIds, CancellationToken token) =>
        participantIds.Count == 0 ? 0 : (await DeliverAsync(tenantId, participantIds, null, token)).Count;

    /// <summary>
    /// People changed unit or sector: they get the live trainings of where they are now, and lose the ones they only had
    /// for being where they were, unless they already started them (then they keep every day). A training handed to
    /// someone who was never in its audience is not touched.
    /// </summary>
    public async Task<AssignmentSync> PlacementChangedAsync(Guid tenantId, IReadOnlyCollection<PlacementBefore> people, CancellationToken token)
    {
        if (people.Count == 0) return AssignmentSync.Nothing;
        var tracks = await LiveTracksAsync(tenantId, null, token);
        if (tracks.Count == 0) return AssignmentSync.Nothing;

        var ids = people.Select(person => person.ParticipantId).Distinct().ToArray();
        var added = await DeliverAsync(tenantId, ids, null, token);
        var audiences = await TrainingAudienceService.OfAsync(db, tenantId, tracks.Select(track => track.SipatId).Distinct().ToArray(), token);
        var current = await db.Users.AsNoTracking().Where(user => user.TenantId == tenantId && ids.Contains(user.Id))
            .Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId))
            .ToDictionaryAsync(user => user.Id, token);
        var leaving = (
            from person in people
            where current.ContainsKey(person.ParticipantId)
            from audience in audiences
            where audience.Value.Includes(person.UnitId, person.SectorId) &&
                !audience.Value.Includes(current[person.ParticipantId].UnitId, current[person.ParticipantId].SectorId)
            select (person.ParticipantId, audience.Key)).ToArray();
        var removed = await RemoveUntouchedAsync(tenantId, leaving, tracks, token);
        return new AssignmentSync(added.Count, removed, added.Select(item => item.SipatTitle).Distinct().ToArray());
    }

    /// <summary>
    /// A training changed who it is for. If it is live, the people it now includes get its days, and the ones it no
    /// longer includes lose them, unless they already started it.
    /// </summary>
    public async Task<AssignmentSync> AudienceChangedAsync(Guid tenantId, Guid sipatId, TrainingAudience before, CancellationToken token)
    {
        var tracks = await LiveTracksAsync(tenantId, sipatId, token);
        if (tracks.Count == 0) return AssignmentSync.Nothing;

        var added = await DeliverAsync(tenantId, null, sipatId, token);
        var audience = (await TrainingAudienceService.OfAsync(db, tenantId, [sipatId], token))[sipatId];
        var people = await db.Users.AsNoTracking().Where(user => user.TenantId == tenantId)
            .Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId)).ToListAsync(token);
        var leaving = people
            .Where(person => before.Includes(person.UnitId, person.SectorId) && !audience.Includes(person.UnitId, person.SectorId))
            .Select(person => (person.Id, sipatId)).ToArray();
        var removed = await RemoveUntouchedAsync(tenantId, leaving, tracks, token);
        return new AssignmentSync(added.Count, removed, added.Select(item => item.SipatTitle).Distinct().ToArray());
    }

    /// <summary>Adds, for the people given (or everyone), each live day that is for them and that they do not have.</summary>
    private async Task<List<LiveTrack>> DeliverAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, Guid? onlySipatId, CancellationToken token)
    {
        var added = new List<LiveTrack>();
        var tracks = await LiveTracksAsync(tenantId, onlySipatId, token);
        if (tracks.Count == 0) return added;
        var people = await ActiveParticipantsAsync(tenantId, participantIds, token);
        if (people.Count == 0) return added;

        var trackIds = tracks.Select(track => track.TrackId).ToArray();
        var personIds = people.Select(person => person.Id).ToArray();
        var audiences = await TrainingAudienceService.OfAsync(db, tenantId, tracks.Select(track => track.SipatId).Distinct().ToArray(), token);
        // a revoked day counts as known: it was taken away on purpose
        var known = (await db.LearningAssignments.AsNoTracking()
            .Where(item => item.TenantId == tenantId && trackIds.Contains(item.TrackId) && personIds.Contains(item.ParticipantId))
            .Select(item => new { item.TrackId, item.ParticipantId }).ToArrayAsync(token))
            .Select(item => (item.TrackId, item.ParticipantId)).ToHashSet();

        var tenant = new TenantId(tenantId);
        var now = clock.GetUtcNow();
        foreach (var person in people)
        {
            foreach (var track in tracks)
            {
                if (known.Contains((track.TrackId, person.Id)) || !audiences[track.SipatId].Includes(person.UnitId, person.SectorId)) continue;
                await learning.AddAssignmentAsync(LearningAssignment.Create(tenant, track.TrackId, person.Id, now).Value, token);
                added.Add(track);
            }
        }

        if (added.Count > 0) await db.SaveChangesAsync(token);
        return added;
    }

    /// <summary>
    /// Takes a training away from the people who left its audience and never opened it. With progress on any of its days,
    /// the person keeps all of them. The days are deleted, not revoked, so someone who comes back gets them again.
    /// </summary>
    private async Task<int> RemoveUntouchedAsync(Guid tenantId, IReadOnlyCollection<(Guid ParticipantId, Guid SipatId)> leaving,
        IReadOnlyList<LiveTrack> tracks, CancellationToken token)
    {
        var removed = 0;
        foreach (var group in leaving.GroupBy(item => item.SipatId))
        {
            var trackIds = tracks.Where(track => track.SipatId == group.Key).Select(track => track.TrackId).ToArray();
            if (trackIds.Length == 0) continue;
            var personIds = group.Select(item => item.ParticipantId).Distinct().ToArray();
            var started = await db.LearningProgress.AsNoTracking()
                .Where(item => item.TenantId == tenantId && trackIds.Contains(item.TrackId) && personIds.Contains(item.ParticipantId))
                .Select(item => item.ParticipantId).Distinct().ToListAsync(token);
            var untouched = personIds.Except(started).ToArray();
            if (untouched.Length == 0) continue;
            removed += await db.LearningAssignments
                .Where(item => item.TenantId == tenantId && trackIds.Contains(item.TrackId) && untouched.Contains(item.ParticipantId) && item.RevokedAt == null)
                .ExecuteDeleteAsync(token);
        }

        return removed;
    }

    /// <summary>The active people of the company who take trainings (all of them, or the ones given), with where each one is.</summary>
    private async Task<List<PlacedParticipant>> ActiveParticipantsAsync(Guid tenantId, IReadOnlyCollection<Guid>? participantIds, CancellationToken token)
    {
        var role = PlatformRoles.Participant.ToUpperInvariant();
        var people = db.Users.AsNoTracking()
            .Where(user => user.TenantId == tenantId && user.IsActive && db.UserRoles.Any(link =>
                link.UserId == user.Id && db.Roles.Any(item => item.Id == link.RoleId && item.NormalizedName == role)));
        if (participantIds is not null)
        {
            var ids = participantIds.Distinct().ToArray();
            people = people.Where(user => ids.Contains(user.Id));
        }

        return await people.Select(user => new PlacedParticipant(user.Id, user.UnitId, user.SectorId)).ToListAsync(token);
    }

    /// <summary>The days of the company's trainings that are published and not over yet (of all of them, or of one).</summary>
    private async Task<List<LiveTrack>> LiveTracksAsync(Guid tenantId, Guid? onlySipatId, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        return await (
            from track in db.LearningTracks.AsNoTracking()
            join sipat in db.SipatEvents.AsNoTracking() on track.SipatEventId equals sipat.Id
            where track.TenantId == tenantId && sipat.TenantId == tenantId && sipat.Status == SipatEventStatus.Published && sipat.EndsAt > now
                && (onlySipatId == null || sipat.Id == onlySipatId)
            select new LiveTrack(track.Id, sipat.Id, sipat.Title)).ToListAsync(token);
    }

    private sealed record LiveTrack(Guid TrackId, Guid SipatId, string SipatTitle);

    private sealed record PlacedParticipant(Guid Id, Guid? UnitId, Guid? SectorId);

    /// <summary>
    /// Brings a day's track to what the training has now. Once some participant watched or played something in it, the
    /// change goes in around what was done (see <see cref="MergeDayAsync"/>), instead of replacing everything; in a
    /// training that is over, such a day is history and takes no more than extras.
    /// </summary>
    private async Task<bool> RefreshDayTrackAsync(LearningTrackEntity track, PlatformCourse course, bool over, CancellationToken token)
    {
        if (track.CurrentRevisionId is not Guid revisionId) return false;
        if (await db.LearningProgress.AnyAsync(item => item.TrackId == track.Id, token)
            || await db.LearningActivityOutcomes.AnyAsync(item => item.TenantId == track.TenantId && item.RevisionId == revisionId, token))
            return await MergeBonusLessonsAsync(track, revisionId, course, token)
                || (!over && await MergeDayAsync(track, revisionId, course, token));

        var snapshot = await CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return false;
        var entity = await db.LearningContentSnapshots.SingleAsync(item => item.RevisionId == revisionId, token);
        var current = await db.LearningLessons.Where(item => item.RevisionId == revisionId).ToListAsync(token);
        var fresh = current.Count == course.Videos.Count
            && current.OrderBy(item => item.Position).Select(item => (item.ProviderAssetReference, item.IsBonus))
                .SequenceEqual(course.Videos.Select(video => (LessonReference.For(video), IsBonus(video))));

        track.Title = course.Title;
        track.Description = course.Description;
        entity.ContentJson = JsonSerializer.Serialize(snapshot.Value, EfLearningEngagementStore.JsonOptions);
        if (fresh) return true;

        var scratch = LearningTrackRevision.CreateDraft(track.Id, new TenantId(track.TenantId), 1, clock.GetUtcNow()).Value;
        foreach (var video in course.Videos)
            scratch.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, IsBonus(video));
        db.LearningLessons.RemoveRange(current);
        db.LearningLessons.AddRange(scratch.Lessons.Select(item => new LearningLessonEntity
        {
            Id = item.Id,
            TenantId = track.TenantId,
            TrackId = track.Id,
            RevisionId = revisionId,
            Title = item.Title,
            Description = item.Description,
            Position = item.Position,
            ProviderAssetReference = item.ProviderAssetReference,
            DurationMilliseconds = item.DurationMilliseconds,
            IsBonus = item.IsBonus
        }));
        return true;
    }

    /// <summary>
    /// Brings to a track people already follow only the extras added to or taken out of its course, and the YouTube or
    /// Vimeo extras that now have their length and start to count. Every house lesson
    /// keeps its row (id, progress, completion, certificate), extras are matched by their link, and the answers given
    /// to the games in the middle of a house video follow that video to its new place. Anything else (a house video
    /// added, removed or moved, other games, nothing changed at all) is not for this: it touches nothing and returns false.
    /// </summary>
    private async Task<bool> MergeBonusLessonsAsync(LearningTrackEntity track, Guid revisionId, PlatformCourse course, CancellationToken token)
    {
        var tenantId = track.TenantId;
        var old = (await db.LearningLessons.Where(item => item.TenantId == tenantId && item.RevisionId == revisionId).ToListAsync(token))
            .OrderBy(item => item.Position).ToList();
        var next = course.Videos;
        var oldReferences = old.Select(item => item.ProviderAssetReference).ToArray();
        var nextReferences = next.Select(LessonReference.For).ToArray();
        if (old.Count == 0) return false;
        if (oldReferences.Distinct().Count() != old.Count || nextReferences.Distinct().Count() != next.Count) return false;
        if (old.Any(item => item.IsBonus && !LessonReference.IsBonus(item.ProviderAssetReference))) return false;
        // a YouTube or Vimeo extra that now has its length starts to count: it keeps its row and becomes a house lesson
        var promoted = next.Where(video => !IsBonus(video))
            .Select(LessonReference.For)
            .Where(reference => old.Any(item => item.IsBonus && item.ProviderAssetReference == reference))
            .ToHashSet();
        if (oldReferences.SequenceEqual(nextReferences) && promoted.Count == 0) return false;
        var oldHouse = Enumerable.Range(0, old.Count).Where(index => !old[index].IsBonus).ToArray();
        var nextHouse = Enumerable.Range(0, next.Count)
            .Where(index => !IsBonus(next[index]) && !promoted.Contains(nextReferences[index])).ToArray();
        if (!oldHouse.Select(index => oldReferences[index]).SequenceEqual(nextHouse.Select(index => nextReferences[index]))) return false;

        var nextIndex = Enumerable.Range(0, next.Count).ToDictionary(index => nextReferences[index]);
        var removed = old.Where(item => !nextIndex.ContainsKey(item.ProviderAssetReference)).ToArray();
        var removedIds = removed.Select(item => item.Id).ToArray();
        if (await db.LearningProgress.AnyAsync(item => item.TenantId == tenantId && removedIds.Contains(item.LessonId), token)) return false;

        // the answers are kept by the place of the game, so the games must be the very same ones
        var snapshot = await CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return false;
        var stored = await db.LearningContentSnapshots.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.RevisionId == revisionId, token);
        if (stored is null) return false;
        var previous = JsonSerializer.Deserialize<LearningContentSnapshot>(stored.ContentJson, EfLearningEngagementStore.JsonOptions);
        if (previous?.Placements is null || previous.Videos is null || previous.Videos.Count != old.Count
            || previous.Videos.Any(item => item?.Checkpoints is null)) return false;
        if (previous.GamificationEnabled != snapshot.Value.GamificationEnabled
            || !previous.Placements.Select(item => item.ModuleId).SequenceEqual(snapshot.Value.Placements.Select(item => item.ModuleId))
            || next.Where(video => IsBonus(video) || promoted.Contains(LessonReference.For(video))).Any(video => video.Checkpoints.Count > 0)
            || oldHouse.Where((index, house) => !previous.Videos[index].Checkpoints.SequenceEqual(snapshot.Value.Videos[nextHouse[house]].Checkpoints)).Any())
            return false;

        // only house videos have games in the middle, so every answer must belong to one of them
        var answered = await db.LearningActivityOutcomes.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.RevisionId == revisionId && item.ActivityId.StartsWith(CheckpointPrefix))
            .Select(item => item.ActivityId).Distinct().ToListAsync(token);
        if (answered.Any(id => CheckpointLessonIndex(id) is not int index || !oldHouse.Contains(index))) return false;

        var scratch = LearningTrackRevision.CreateDraft(track.Id, new TenantId(tenantId), 1, clock.GetUtcNow()).Value;
        foreach (var video in next)
            if (!scratch.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, IsBonus(video)).IsSuccess) return false;
        var fresh = scratch.Lessons.OrderBy(item => item.Position).ToArray();
        var sections = SectionTitles(course);
        var kept = old.Except(removed).ToDictionary(item => item.ProviderAssetReference);

        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(token) : null;
        // positions are unique per revision: first everything parks past both lists, then lands in its place
        var parking = Math.Max(old.Max(item => item.Position), next.Count);
        db.LearningLessons.RemoveRange(removed);
        foreach (var lesson in kept.Values) lesson.Position = parking + nextIndex[lesson.ProviderAssetReference] + 1;
        await db.SaveChangesAsync(token);

        for (var index = 0; index < next.Count; index++)
        {
            var section = sections.GetValueOrDefault(next[index].Id);
            if (kept.TryGetValue(nextReferences[index], out var lesson))
            {
                lesson.Position = index + 1;
                if (!lesson.IsBonus) continue;
                lesson.IsBonus = fresh[index].IsBonus;
                lesson.Title = fresh[index].Title;
                lesson.DurationMilliseconds = fresh[index].DurationMilliseconds;
                lesson.SectionTitle = section;
                continue;
            }
            db.LearningLessons.Add(new LearningLessonEntity
            {
                Id = fresh[index].Id,
                TenantId = tenantId,
                TrackId = track.Id,
                RevisionId = revisionId,
                Title = fresh[index].Title,
                Description = fresh[index].Description,
                Position = index + 1,
                ProviderAssetReference = fresh[index].ProviderAssetReference,
                DurationMilliseconds = fresh[index].DurationMilliseconds,
                IsBonus = fresh[index].IsBonus,
                SectionTitle = section
            });
        }
        track.Title = course.Title;
        track.Description = course.Description;
        stored.ContentJson = JsonSerializer.Serialize(snapshot.Value, EfLearningEngagementStore.JsonOptions);
        await db.SaveChangesAsync(token);

        // a game in the middle of a video is known by the video's place: its answers follow the house video. Moving up
        // from the last one and down from the first one, an id is always free when it is taken
        var moves = Enumerable.Range(0, oldHouse.Length).Select(house => (From: oldHouse[house], To: nextHouse[house])).ToArray();
        var ordered = moves.Where(move => move.To > move.From).OrderByDescending(move => move.From)
            .Concat(moves.Where(move => move.To < move.From).OrderBy(move => move.From));
        foreach (var (from, to) in ordered)
        {
            var oldPrefix = $"{CheckpointPrefix}{from}-";
            var newPrefix = $"{CheckpointPrefix}{to}-";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE learning."LearningActivityOutcomes"
                SET "ActivityId" = {newPrefix} || substr("ActivityId", {oldPrefix.Length + 1})
                WHERE "TenantId" = {tenantId} AND "RevisionId" = {revisionId} AND left("ActivityId", {oldPrefix.Length}) = {oldPrefix}
                """, token);
        }

        if (transaction is not null) await transaction.CommitAsync(token);
        return true;
    }

    /// <summary>
    /// Brings a day people already started to what the training has now: videos and games added, moved or taken out.
    /// Nothing anyone did is lost. A video that stays keeps its row (progress, completion); one taken out with progress
    /// leaves the day with that progress kept, and has it back if it returns; the answers follow their game to its new
    /// place, and those of a game taken out are kept aside. False when there is nothing to change.
    /// </summary>
    private async Task<bool> MergeDayAsync(LearningTrackEntity track, Guid revisionId, PlatformCourse course, CancellationToken token)
    {
        var tenantId = track.TenantId;
        var next = course.Videos;
        var nextReferences = next.Select(LessonReference.For).ToArray();
        var old = (await db.LearningLessons.Where(item => item.TenantId == tenantId && item.RevisionId == revisionId).ToListAsync(token))
            .OrderBy(item => item.Position).ToList();
        var oldReferences = old.Select(item => item.ProviderAssetReference).ToArray();
        // lessons are told apart by what they play: the same thing twice in a day cannot be followed
        if (oldReferences.Distinct().Count() != old.Count || nextReferences.Distinct().Count() != next.Count) return false;

        var snapshot = await CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return false;
        var stored = await db.LearningContentSnapshots.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.RevisionId == revisionId, token);
        if (stored is null) return false;
        var previous = JsonSerializer.Deserialize<LearningContentSnapshot>(stored.ContentJson, EfLearningEngagementStore.JsonOptions);
        if (previous?.Placements is null || previous.Videos is null || previous.Videos.Any(item => item?.Checkpoints is null)) return false;

        var content = JsonSerializer.Serialize(snapshot.Value, EfLearningEngagementStore.JsonOptions);
        var sameVideos = oldReferences.SequenceEqual(nextReferences)
            && old.Select(item => item.IsBonus).SequenceEqual(next.Select(IsBonus));
        if (sameVideos && stored.ContentJson == content) return false;

        // what a new video needs to become a lesson is checked before anything is touched
        var scratch = LearningTrackRevision.CreateDraft(track.Id, new TenantId(tenantId), 1, clock.GetUtcNow()).Value;
        foreach (var video in next)
            if (!scratch.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, IsBonus(video)).IsSuccess) return false;

        await using var transaction = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(token) : null;
        if (!sameVideos) await MergeLessonsAsync(track, revisionId, course, old, scratch.Lessons, token);

        var answered = await db.LearningActivityOutcomes.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.RevisionId == revisionId)
            .Select(item => item.ActivityId).Distinct().ToListAsync(token);
        var moves = ActivityMoves(previous, oldReferences, snapshot.Value, nextReferences, answered);
        track.Title = course.Title;
        track.Description = course.Description;
        stored.ContentJson = content;
        await db.SaveChangesAsync(token);

        // an answer is known by its game's place: first every one that moves steps out, then each lands in its new place
        foreach (var (from, _) in moves) await RenameActivityAsync(tenantId, revisionId, from, MovingPrefix + from, token);
        foreach (var (from, to) in moves) await RenameActivityAsync(tenantId, revisionId, MovingPrefix + from, to, token);

        if (transaction is not null) await transaction.CommitAsync(token);
        return true;
    }

    /// <summary>The lessons of a day people already started, as the training has its videos now.</summary>
    private async Task MergeLessonsAsync(LearningTrackEntity track, Guid revisionId, PlatformCourse course, List<LearningLessonEntity> old,
        IReadOnlyList<LearningLesson> fresh, CancellationToken token)
    {
        var tenantId = track.TenantId;
        var wanted = fresh.Select(item => item.ProviderAssetReference).ToHashSet();
        var leaving = old.Where(item => !wanted.Contains(item.ProviderAssetReference)).ToArray();
        var leavingIds = leaving.Select(item => item.Id).ToArray();
        var watched = (await db.LearningProgress.AsNoTracking().Where(item => item.TenantId == tenantId && leavingIds.Contains(item.LessonId))
            .Select(item => item.LessonId).Distinct().ToListAsync(token)).ToHashSet();
        // the lessons that left this day with progress: one whose video comes back takes its place again, progress and all
        var aside = await db.LearningTrackRevisions.SingleOrDefaultAsync(item =>
            item.TenantId == tenantId && item.TrackId == track.Id && item.RevisionNumber == AsideRevisionNumber, token);
        if (aside is null && watched.Count > 0)
        {
            aside = new LearningTrackRevisionEntity
            {
                Id = Guid.NewGuid(),
                TrackId = track.Id,
                TenantId = tenantId,
                RevisionNumber = AsideRevisionNumber,
                Status = nameof(LearningTrackRevisionStatus.Published),
                CreatedAt = clock.GetUtcNow(),
                PublishedAt = clock.GetUtcNow()
            };
            db.LearningTrackRevisions.Add(aside);
        }
        var asideId = aside?.Id;
        var waiting = asideId is null ? []
            : await db.LearningLessons.Where(item => item.TenantId == tenantId && item.RevisionId == asideId).ToListAsync(token);

        // positions are unique per revision: first everything parks past both lists, then lands in its place
        var parking = Math.Max(old.Select(item => item.Position).DefaultIfEmpty(0).Max(), fresh.Count);
        for (var index = 0; index < old.Count; index++) old[index].Position = parking + index + 1;
        await db.SaveChangesAsync(token);

        var asidePosition = waiting.Select(item => item.Position).DefaultIfEmpty(0).Max();
        foreach (var lesson in leaving)
        {
            if (watched.Contains(lesson.Id))
            {
                lesson.RevisionId = asideId!.Value;
                lesson.Position = ++asidePosition;
            }
            else db.LearningLessons.Remove(lesson);
        }

        var sections = SectionTitles(course);
        var kept = old.Except(leaving).Concat(waiting.Where(item => wanted.Contains(item.ProviderAssetReference)))
            .GroupBy(item => item.ProviderAssetReference).ToDictionary(group => group.Key, group => group.First());
        for (var index = 0; index < fresh.Count; index++)
        {
            var section = sections.GetValueOrDefault(course.Videos[index].Id);
            if (kept.TryGetValue(fresh[index].ProviderAssetReference, out var lesson))
            {
                lesson.RevisionId = revisionId;
                lesson.Position = index + 1;
                // what was watched was measured against the length the lesson has: only an extra, never measured, changes it
                if (!lesson.IsBonus) continue;
                lesson.IsBonus = fresh[index].IsBonus;
                lesson.Title = fresh[index].Title;
                lesson.DurationMilliseconds = fresh[index].DurationMilliseconds;
                lesson.SectionTitle = section;
                continue;
            }
            db.LearningLessons.Add(new LearningLessonEntity
            {
                Id = fresh[index].Id,
                TenantId = tenantId,
                TrackId = track.Id,
                RevisionId = revisionId,
                Title = fresh[index].Title,
                Description = fresh[index].Description,
                Position = index + 1,
                ProviderAssetReference = fresh[index].ProviderAssetReference,
                DurationMilliseconds = fresh[index].DurationMilliseconds,
                IsBonus = fresh[index].IsBonus,
                SectionTitle = section
            });
        }
        await db.SaveChangesAsync(token);
    }

    /// <summary>
    /// Where the answers given so far go when a day's games change: each follows its game (in the same spot first, then
    /// wherever the game is now). Those of a game that left are kept aside, and come back with it.
    /// </summary>
    private static List<(string From, string To)> ActivityMoves(LearningContentSnapshot previous, IReadOnlyList<string> oldReferences,
        LearningContentSnapshot next, IReadOnlyList<string> nextReferences, IReadOnlyCollection<string> answered)
    {
        var places = Activities(previous, oldReferences).ToDictionary(item => item.Id);
        // an answer with no place in the day was kept aside by an earlier change: its game may be back
        var answers = answered.Order(StringComparer.Ordinal)
            .Select(id => places.TryGetValue(id, out var place) ? place : new ActivityPlace(id, AsideGame(id), null)).ToArray();
        var free = Activities(next, nextReferences);
        var landing = new Dictionary<string, string>();
        foreach (var sameSpot in new[] { true, false })
        {
            foreach (var answer in answers.Where(item => item.Game is not null && !landing.ContainsKey(item.Id)))
            {
                var at = free.FindIndex(place => place.Game == answer.Game && (!sameSpot || place.Spot == answer.Spot));
                if (at < 0) continue;
                landing[answer.Id] = free[at].Id;
                free.RemoveAt(at);
            }
        }

        var used = answered.ToHashSet();
        var moves = new List<(string From, string To)>();
        foreach (var answer in answers)
        {
            if (landing.TryGetValue(answer.Id, out var place))
            {
                if (place != answer.Id) moves.Add((answer.Id, place));
            }
            else if (!answer.Id.StartsWith(AsidePrefix, StringComparison.Ordinal))
            {
                var number = 0;
                while (!used.Add($"{AsidePrefix}{answer.Game ?? Guid.Empty:N}-{number}")) number++;
                moves.Add((answer.Id, $"{AsidePrefix}{answer.Game ?? Guid.Empty:N}-{number}"));
            }
        }
        return moves;
    }

    /// <summary>A game of a day: its id for the participant, which game it is, and where it is (between the videos, or in one of them).</summary>
    private sealed record ActivityPlace(string Id, Guid? Game, string? Spot);

    private static List<ActivityPlace> Activities(LearningContentSnapshot content, IReadOnlyList<string> references)
    {
        var result = content.Placements.Select((item, index) => new ActivityPlace($"placement-{index}", item.ModuleId, "between")).ToList();
        for (var video = 0; video < content.Videos.Count && video < references.Count; video++)
            foreach (var (checkpoint, index) in content.Videos[video].Checkpoints.Select((item, index) => (item, index)))
                result.Add(new ActivityPlace($"{CheckpointPrefix}{video}-{index}", checkpoint.ModuleId, references[video]));
        return result;
    }

    private Task<int> RenameActivityAsync(Guid tenantId, Guid revisionId, string from, string to, CancellationToken token) =>
        db.LearningActivityOutcomes
            .Where(item => item.TenantId == tenantId && item.RevisionId == revisionId && item.ActivityId == from)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ActivityId, to), token);

    /// <summary>The game of an answer kept aside (<c>aside-{game}-{n}</c>), or null when the id is not one.</summary>
    private static Guid? AsideGame(string activityId) =>
        activityId.StartsWith(AsidePrefix, StringComparison.Ordinal)
            && Guid.TryParseExact(activityId[AsidePrefix.Length..].Split('-')[0], "N", out var game) && game != Guid.Empty ? game : null;

    /// <summary>The answers of a game that left the day: no game of a day has such an id, so they wait there.</summary>
    private const string AsidePrefix = "aside-";

    /// <summary>An answer on its way from one place to another, inside the transaction that moves it.</summary>
    private const string MovingPrefix = "moving-";

    /// <summary>The revision that holds the lessons taken out of a track with progress; a real revision never gets this far.</summary>
    private const int AsideRevisionNumber = int.MaxValue;

    private const string CheckpointPrefix = "checkpoint-";

    /// <summary>The 0-based lesson index of a checkpoint activity id (<c>checkpoint-{index}-{n}</c>), or null when it is not one.</summary>
    private static int? CheckpointLessonIndex(string activityId)
    {
        var parts = activityId[CheckpointPrefix.Length..].Split('-');
        return parts.Length == 2
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _)
            ? index : null;
    }

    /// <summary>The name of the course lesson ("Aula") each video sits in.</summary>
    private static Dictionary<Guid, string> SectionTitles(PlatformCourse course) =>
        (course.Lessons ?? [])
            .SelectMany(group => group.VideoIds.Select(id => (id, group.Title)))
            .ToDictionary(item => item.id, item => item.Title);

    public async Task<Result<LearningContentSnapshot>> CreateSnapshotAsync(PlatformCourse course, CancellationToken token)
    {
        var ids = course.Modules.Select(item => item.ModuleId).Concat(course.Videos.SelectMany(item => item.Checkpoints).Select(item => item.ModuleId)).Distinct();
        var games = new List<GameModule>();
        foreach (var id in ids)
        {
            var game = await modules.FindAsync(id, token);
            if (game is null || (game.GameType is GamificationGameType.Quiz or GamificationGameType.Scenario
                ? game.Questions.Count == 0 : game.Content is null))
                return Failure<LearningContentSnapshot>("learning.activity_invalid", "Revise os jogos e perguntas antes de associar este curso.");
            games.Add(game);
        }
        return Result<LearningContentSnapshot>.Success(new(
            // ter atividades no curso basta: o interruptor antigo não pode esconder o que o editor mostra
            course.GamificationEnabled || games.Count > 0, games, course.Modules,
            course.Videos.Select(item => new SnapshotVideo(item.Id, item.Checkpoints)).ToArray()));
    }

    /// <summary>
    /// An extra never counts: a YouTube or Vimeo video without a known length. With its length it counts like ours,
    /// watched in order through the provider's player.
    /// </summary>
    internal static bool IsBonus(PlatformCourseVideo video) => video.Provider != VideoProvider.Sipat && video.DurationMilliseconds <= 0;

    private static bool HasHouseVideo(IReadOnlyList<PlatformCourseVideo> videos) => videos.Any(video => !IsBonus(video));

    private static Result<T> Failure<T>(string code, string message) where T : notnull =>
        Result<T>.Failure(new DomainError(code, message));
}
