using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

public sealed class EfLearningStore(
    PlatformDbContext dbContext,
    UserManager<PlatformIdentityUser> userManager,
    TrainingReach trainings) : ILearningStore
{
    public Task<bool> SipatBelongsToTenantAsync(
        TenantId tenantId,
        Guid sipatEventId,
        CancellationToken cancellationToken) =>
        dbContext.SipatEvents.AsNoTracking().AnyAsync(
            sipatEvent =>
                sipatEvent.TenantId == tenantId.Value &&
                sipatEvent.Id == sipatEventId &&
                sipatEvent.Status != SipatEventStatus.Cancelled,
            cancellationToken);

    public async Task<bool> IsActiveParticipantAsync(
        TenantId tenantId,
        Guid participantId,
        CancellationToken cancellationToken)
    {
        var participant = await dbContext.Users.AsNoTracking().SingleOrDefaultAsync(
            user => user.TenantId == tenantId.Value && user.Id == participantId && user.IsActive,
            cancellationToken);
        return participant is not null &&
               await userManager.IsInRoleAsync(participant, BuildingBlocks.Application.PlatformRoles.Participant);
    }

    public Task CreateTrackAsync(
        LearningTrack track,
        LearningTrackRevision initialRevision,
        CancellationToken cancellationToken)
    {
        dbContext.LearningTracks.Add(ToEntity(track));
        dbContext.LearningTrackRevisions.Add(ToEntity(initialRevision));
        return Task.CompletedTask;
    }

    public async Task<LearningTrack?> FindTrackAsync(
        TenantId tenantId,
        Guid trackId,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.LearningTracks.AsNoTracking().SingleOrDefaultAsync(
            track => track.TenantId == tenantId.Value && track.Id == trackId,
            cancellationToken);
        return entity is null ? null : ToDomain(entity);
    }

    public async Task<IReadOnlyList<LearningTrackSummary>> ListTenantTracksAsync(
        TenantId tenantId,
        CancellationToken cancellationToken)
    {
        var summaries = await dbContext.LearningTracks.AsNoTracking()
            .OfCompany(tenantId.Value)
            .OrderBy(track => track.Title)
            .ThenBy(track => track.Id)
            .Select(track => new LearningTrackSummary(
                track.Id,
                track.SipatEventId,
                track.Title,
                track.Description,
                dbContext.LearningTrackRevisions
                    .Where(revision =>
                        revision.TenantId == tenantId.Value &&
                        revision.TrackId == track.Id &&
                        revision.Id == track.CurrentRevisionId)
                    .Select(revision => revision.RevisionNumber)
                    .FirstOrDefault(),
                dbContext.LearningLessons.Count(lesson =>
                    lesson.TenantId == tenantId.Value &&
                    lesson.TrackId == track.Id &&
                    lesson.RevisionId == track.CurrentRevisionId &&
                    !lesson.IsBonus),
                track.CurrentRevisionId != null))
            .ToListAsync(cancellationToken);

        return summaries;
    }

    public async Task<LearningTrackRevision?> FindDraftRevisionAsync(
        TenantId tenantId,
        Guid trackId,
        CancellationToken cancellationToken)
    {
        var entity = await dbContext.LearningTrackRevisions.AsNoTracking()
            .Where(revision =>
                revision.TenantId == tenantId.Value &&
                revision.TrackId == trackId &&
                revision.Status == nameof(LearningTrackRevisionStatus.Draft))
            .OrderByDescending(revision => revision.RevisionNumber)
            .FirstOrDefaultAsync(cancellationToken);
        return entity is null
            ? null
            : await ToDomainAsync(entity, cancellationToken);
    }

    public async Task<LearningTrackRevision?> FindCurrentRevisionAsync(
        TenantId tenantId,
        Guid trackId,
        CancellationToken cancellationToken)
    {
        var track = await dbContext.LearningTracks.AsNoTracking().SingleOrDefaultAsync(
            item => item.TenantId == tenantId.Value && item.Id == trackId,
            cancellationToken);
        if (track?.CurrentRevisionId is null)
        {
            return null;
        }

        var revision = await dbContext.LearningTrackRevisions.AsNoTracking().SingleOrDefaultAsync(
            item =>
                item.TenantId == tenantId.Value &&
                item.TrackId == trackId &&
                item.Id == track.CurrentRevisionId &&
                item.Status == nameof(LearningTrackRevisionStatus.Published),
            cancellationToken);
        return revision is null ? null : await ToDomainAsync(revision, cancellationToken);
    }

    public async Task SaveRevisionAsync(
        LearningTrack track,
        LearningTrackRevision revision,
        CancellationToken cancellationToken)
    {
        var revisionEntity = await dbContext.LearningTrackRevisions.SingleOrDefaultAsync(
            item =>
                item.TenantId == track.TenantId.Value &&
                item.TrackId == track.Id &&
                item.Id == revision.Id,
            cancellationToken);
        if (revisionEntity is null)
        {
            throw new InvalidOperationException(
                $"Learning revision {revision.Id:D} was not found for track {track.Id:D}.");
        }

        revisionEntity.Status = revision.Status.ToString();
        revisionEntity.PublishedAt = revision.PublishedAt;
        var existingLessonIds = await dbContext.LearningLessons
            .OfCompany(track.TenantId.Value).Where(lesson => lesson.RevisionId == revision.Id)
            .Select(lesson => lesson.Id)
            .ToListAsync(cancellationToken);
        var newLessons = revision.Lessons
            .Where(lesson => !existingLessonIds.Contains(lesson.Id))
            .Select(lesson => ToEntity(lesson, track.TenantId, track.Id, revision.Id));
        dbContext.LearningLessons.AddRange(newLessons);

        if (revision.Status == LearningTrackRevisionStatus.Published)
        {
            var trackEntity = await dbContext.LearningTracks.SingleOrDefaultAsync(
                item => item.TenantId == track.TenantId.Value && item.Id == track.Id,
                cancellationToken);
            if (trackEntity is null)
            {
                throw new InvalidOperationException($"Learning track {track.Id:D} was not found.");
            }

            trackEntity.CurrentRevisionId = track.CurrentRevisionId;
        }
    }

    public Task AddRevisionAsync(
        LearningTrackRevision revision,
        CancellationToken cancellationToken)
    {
        dbContext.LearningTrackRevisions.Add(ToEntity(revision));
        dbContext.LearningLessons.AddRange(
            revision.Lessons.Select(lesson => ToEntity(
                lesson,
                revision.TenantId,
                revision.TrackId,
                revision.Id)));
        return Task.CompletedTask;
    }

    public Task<bool> IsAssignedAsync(
        TenantId tenantId,
        Guid participantId,
        Guid trackId,
        CancellationToken cancellationToken) =>
        dbContext.LearningAssignments.AsNoTracking().AnyAsync(
            assignment =>
                assignment.TenantId == tenantId.Value &&
                assignment.ParticipantId == participantId &&
                assignment.TrackId == trackId &&
                assignment.RevokedAt == null,
            cancellationToken);

    public Task AddAssignmentAsync(
        LearningAssignment assignment,
        CancellationToken cancellationToken)
    {
        dbContext.LearningAssignments.Add(ToEntity(assignment));
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<LearningTrackCard>> ListAssignedTracksAsync(
        TenantId tenantId,
        Guid participantId,
        TrainingFreeze freeze,
        CancellationToken cancellationToken) =>
        (await LoadAssignedExperiencesAsync(tenantId, participantId, null, freeze, cancellationToken))
            .Select(experience => experience.Track)
            .ToArray();

    public Task<IReadOnlyList<LearningExperience>> ListAssignedExperiencesAsync(
        TenantId tenantId,
        Guid participantId,
        CancellationToken cancellationToken) =>
        LoadAssignedExperiencesAsync(tenantId, participantId, null, TrainingFreeze.None, cancellationToken);

    public Task<IReadOnlyList<LearningParticipantProgress>> ListParticipantProgressAsync(
        TenantId tenantId,
        PeopleScope scope,
        CancellationToken cancellationToken) =>
        ListParticipantProgressAsync(tenantId, null, scope, cancellationToken);

    public Task<IReadOnlyList<LearningParticipantProgress>> ListTrainingProgressAsync(TenantId tenantId, Guid sipatEventId, PeopleScope scope, CancellationToken cancellationToken) =>
        ListParticipantProgressAsync(tenantId, null, scope, cancellationToken, sipatEventId);

    public Task<IReadOnlySet<Guid>?> VisibleTrainingsAsync(TenantId tenantId, CancellationToken cancellationToken) =>
        trainings.VisibleIdsAsync(tenantId.Value, cancellationToken);

    public Task<PersonPlace?> PlaceOfAsync(TenantId tenantId, Guid participantId, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking().Where(user => user.Id == participantId && user.TenantId == tenantId.Value)
            .Select(user => new PersonPlace(user.UnitId)).SingleOrDefaultAsync(cancellationToken);

    public Task<IReadOnlyList<LearningParticipantProgress>> ListParticipantProgressAsync(
        TenantId tenantId,
        Guid participantId,
        CancellationToken cancellationToken) =>
        ListParticipantProgressAsync(tenantId, participantId, PeopleScope.Everyone, cancellationToken);

    private async Task<IReadOnlyList<LearningParticipantProgress>> ListParticipantProgressAsync(
        TenantId tenantId,
        Guid? onlyParticipantId,
        PeopleScope scope,
        CancellationToken cancellationToken,
        Guid? onlySipatEventId = null)
    {
        var assignmentQuery = dbContext.LearningAssignments.AsNoTracking()
            .Where(assignment =>
                assignment.TenantId == tenantId.Value &&
                assignment.RevokedAt == null);
        if (onlyParticipantId is Guid only)
        {
            assignmentQuery = assignmentQuery.Where(assignment => assignment.ParticipantId == only);
        }

        if (onlySipatEventId is Guid training)
        {
            assignmentQuery = assignmentQuery.Where(assignment => dbContext.LearningTracks.Any(track => track.Id == assignment.TrackId && track.SipatEventId == training));
        }

        if (!scope.IsEveryone)
        {
            // the filter runs in the database, so the others never leave it
            var within = dbContext.Users.OfCompany(tenantId.Value).Within(scope).Select(user => user.Id);
            assignmentQuery = assignmentQuery.Where(assignment => within.Contains(assignment.ParticipantId));
        }

        var assignments = await assignmentQuery.ToListAsync(cancellationToken);
        if (assignments.Count == 0)
        {
            return [];
        }

        var participantIds = assignments.Select(assignment => assignment.ParticipantId).Distinct().ToArray();
        var trackIds = assignments.Select(assignment => assignment.TrackId).Distinct().ToArray();
        // only the two columns the rows show, not the whole account (hash, stamps)
        var users = await dbContext.Users.AsNoTracking()
            .OfCompany(tenantId.Value).Where(user => participantIds.Contains(user.Id))
            .Select(user => new { user.Id, user.EmployeeIdentifier, user.DisplayName })
            .ToDictionaryAsync(user => user.Id, cancellationToken);
        var tracks = await dbContext.LearningTracks.AsNoTracking()
            .OfCompany(tenantId.Value).Where(track => trackIds.Contains(track.Id))
            .ToDictionaryAsync(track => track.Id, cancellationToken);
        // the training of each row, for the pages that pick one among what people actually have
        var rowSipatIds = tracks.Values.Select(track => track.SipatEventId).Distinct().ToArray();
        var rowSipats = await dbContext.SipatEvents.AsNoTracking()
            .OfCompany(tenantId.Value).Where(item => rowSipatIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Title, item.StartsAt, item.EndsAt, item.Status })
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var revisionIds = tracks.Values
            .Where(track => track.CurrentRevisionId is not null)
            .Select(track => track.CurrentRevisionId!.Value)
            .Distinct()
            .ToArray();
        if (revisionIds.Length == 0)
        {
            return [];
        }

        var publishedRevisionIds = await dbContext.LearningTrackRevisions.AsNoTracking()
            .Where(revision =>
                revision.TenantId == tenantId.Value &&
                revisionIds.Contains(revision.Id) &&
                revision.Status == nameof(LearningTrackRevisionStatus.Published))
            .Select(revision => revision.Id)
            .ToArrayAsync(cancellationToken);
        // extras are left out of every number: only house lessons and their progress count
        var lessons = await dbContext.LearningLessons.AsNoTracking()
            .OfCompany(tenantId.Value).Where(lesson => publishedRevisionIds.Contains(lesson.RevisionId) && !lesson.IsBonus)
            .ToListAsync(cancellationToken);
        var countedLessonIds = lessons.Select(lesson => lesson.Id).ToHashSet();
        var progress = (await dbContext.LearningProgress.AsNoTracking()
            .Where(item =>
                item.TenantId == tenantId.Value &&
                participantIds.Contains(item.ParticipantId) &&
                publishedRevisionIds.Contains(item.RevisionId))
            .ToListAsync(cancellationToken))
            .Where(item => countedLessonIds.Contains(item.LessonId))
            .ToList();

        var lessonsByRevision = lessons.GroupBy(lesson => lesson.RevisionId)
            .ToDictionary(group => group.Key, group => group.ToArray());
        var progressGroups = progress
            .GroupBy(item => (item.ParticipantId, item.RevisionId))
            .ToArray();
        var progressByParticipantAndRevision = progressGroups
            .ToDictionary(group => group.Key, group => group.Select(ToDomain).ToArray());
        // once per participant and revision, instead of scanning every progress row for each assignment
        var lastAccessByParticipantAndRevision = progressGroups
            .ToDictionary(group => group.Key, group => group.Max(item => item.LastAccessedAt));
        var rows = new List<LearningParticipantProgress>(assignments.Count);

        foreach (var assignment in assignments)
        {
            if (!users.TryGetValue(assignment.ParticipantId, out var user) ||
                !tracks.TryGetValue(assignment.TrackId, out var track) ||
                track.CurrentRevisionId is not Guid revisionId ||
                !publishedRevisionIds.Contains(revisionId) ||
                !lessonsByRevision.TryGetValue(revisionId, out var revisionLessons) ||
                revisionLessons.Length == 0)
            {
                continue;
            }

            progressByParticipantAndRevision.TryGetValue(
                (assignment.ParticipantId, revisionId),
                out var participantProgress);
            participantProgress ??= [];
            var completedLessonCount = participantProgress.Count(item => item.IsCompleted);
            var totalDuration = revisionLessons.Sum(lesson => lesson.DurationMilliseconds);
            var watchedDuration = participantProgress.Sum(item => item.WatchedMilliseconds);
            rows.Add(new LearningParticipantProgress(
                assignment.ParticipantId,
                user.EmployeeIdentifier,
                user.DisplayName,
                assignment.TrackId,
                track.Title,
                assignment.AssignedAt,
                revisionLessons.Length,
                completedLessonCount,
                completedLessonCount == revisionLessons.Length
                    ? 100
                    : totalDuration == 0 ? 0 : Math.Min(99, (int)(watchedDuration * 100m / totalDuration)),
                completedLessonCount == revisionLessons.Length,
                watchedDuration,
                completedLessonCount == revisionLessons.Length ? participantProgress.Max(item => item.CompletedAt) : null,
                participantProgress.Length == 0
                    ? null
                    : lastAccessByParticipantAndRevision[(assignment.ParticipantId, revisionId)],
                track.SipatEventId,
                rowSipats.TryGetValue(track.SipatEventId, out var rowSipat) ? rowSipat.Title : null,
                rowSipat?.StartsAt,
                rowSipat?.EndsAt,
                rowSipat?.Status.ToString(),
                track.DayPosition,
                track.OpensOn));
        }

        return rows
            .OrderBy(item => item.DisplayName)
            .ThenBy(item => item.TrackTitle)
            .ToArray();
    }

    public async Task<LearningExperience?> GetAssignedExperienceAsync(
        TenantId tenantId,
        Guid participantId,
        Guid trackId,
        CancellationToken cancellationToken) =>
        (await LoadAssignedExperiencesAsync(tenantId, participantId, trackId, TrainingFreeze.None, cancellationToken))
            .FirstOrDefault();

    /// <summary>
    /// The tracks assigned to the participant (all of them, or only <paramref name="onlyTrackId"/>),
    /// newest assignment first. A fixed number of queries however many Days the SIPAT has.
    /// </summary>
    private async Task<IReadOnlyList<LearningExperience>> LoadAssignedExperiencesAsync(
        TenantId tenantId,
        Guid participantId,
        Guid? onlyTrackId,
        TrainingFreeze freeze,
        CancellationToken cancellationToken)
    {
        var tenant = tenantId.Value;
        var assignments = dbContext.LearningAssignments.AsNoTracking().StillRunning(dbContext, freeze)
            .Where(assignment =>
                assignment.TenantId == tenant &&
                assignment.ParticipantId == participantId &&
                assignment.RevokedAt == null);
        if (onlyTrackId is Guid only)
        {
            assignments = assignments.Where(assignment => assignment.TrackId == only);
        }

        var trackIds = await assignments
            .OrderByDescending(assignment => assignment.AssignedAt)
            .Select(assignment => assignment.TrackId)
            .ToListAsync(cancellationToken);
        if (trackIds.Count == 0)
        {
            return [];
        }

        var distinctTrackIds = trackIds.Distinct().ToArray();
        var tracks = await dbContext.LearningTracks.AsNoTracking()
            .OfCompany(tenant).Where(track => distinctTrackIds.Contains(track.Id))
            .ToDictionaryAsync(track => track.Id, cancellationToken);
        var currentRevisionIds = tracks.Values
            .Where(track => track.CurrentRevisionId is not null)
            .Select(track => track.CurrentRevisionId!.Value)
            .Distinct()
            .ToArray();
        if (currentRevisionIds.Length == 0)
        {
            return [];
        }

        var revisions = await dbContext.LearningTrackRevisions.AsNoTracking()
            .Where(revision =>
                revision.TenantId == tenant &&
                currentRevisionIds.Contains(revision.Id) &&
                revision.Status == nameof(LearningTrackRevisionStatus.Published))
            .ToDictionaryAsync(revision => revision.Id, cancellationToken);
        if (revisions.Count == 0)
        {
            return [];
        }

        var revisionIds = revisions.Keys.ToArray();
        var lessonsByRevision = (await dbContext.LearningLessons.AsNoTracking()
                .OfCompany(tenant).Where(lesson => revisionIds.Contains(lesson.RevisionId))
                .ToListAsync(cancellationToken))
            .GroupBy(lesson => lesson.RevisionId)
            .ToDictionary(group => group.Key, group => group.OrderBy(lesson => lesson.Position).ToArray());
        var progressByRevision = (await dbContext.LearningProgress.AsNoTracking()
                .Where(progress =>
                    progress.TenantId == tenant &&
                    progress.ParticipantId == participantId &&
                    revisionIds.Contains(progress.RevisionId))
                .ToListAsync(cancellationToken))
            .GroupBy(progress => progress.RevisionId)
            .ToDictionary(group => group.Key, group => group.ToDictionary(progress => progress.LessonId));
        // the picture of each of our videos (chosen for it, or a frame taken when it was converted)
        var catalogVideoIds = lessonsByRevision.Values.SelectMany(items => items)
            .Select(lesson => CatalogVideoId(lesson.ProviderAssetReference)).OfType<Guid>().Distinct().ToArray();
        var thumbnails = catalogVideoIds.Length == 0
            ? new Dictionary<Guid, DateTimeOffset>()
            : await dbContext.PlatformCourseVideos.AsNoTracking()
                .Where(video => catalogVideoIds.Contains(video.Id) && video.ThumbnailUpdatedAt != null)
                .ToDictionaryAsync(video => video.Id, video => video.ThumbnailUpdatedAt!.Value, cancellationToken);
        var revisionsWithCover = (await dbContext.LearningContentSnapshots.AsNoTracking()
                .OfCompany(tenant).Where(item => revisionIds.Contains(item.RevisionId) && item.CoverData != null)
                .Select(item => item.RevisionId)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();
        var sipatIds = tracks.Values.Select(track => track.SipatEventId).Distinct().ToArray();
        var sipats = await dbContext.SipatEvents.AsNoTracking()
            .OfCompany(tenant).Where(item => sipatIds.Contains(item.Id))
            .Select(item => new
            {
                item.Id,
                item.Title,
                item.StartsAt,
                item.EndsAt,
                item.Status,
                // the training's cover as "Conteúdos" shows it: when it changes, so does its address
                Cover = dbContext.PlatformCourses.Where(course => course.Id == item.CourseId && course.CoverContentType != null)
                    .Select(course => course.CoverUpdatedAt).FirstOrDefault(),
                HasCover = dbContext.PlatformCourses.Any(course => course.Id == item.CourseId && course.CoverContentType != null),
            })
            .ToDictionaryAsync(item => item.Id, cancellationToken);

        var experiences = new List<LearningExperience>(trackIds.Count);
        foreach (var trackId in trackIds)
        {
            if (!tracks.TryGetValue(trackId, out var trackEntity) ||
                trackEntity.CurrentRevisionId is not Guid revisionId ||
                !revisions.TryGetValue(revisionId, out var revision) ||
                revision.TrackId != trackId)
            {
                continue;
            }

            var lessonEntities = lessonsByRevision.GetValueOrDefault(revisionId) ?? [];
            var progressEntities = progressByRevision.GetValueOrDefault(revisionId) ??
                new Dictionary<Guid, LearningProgressEntity>();
            var lessons = lessonEntities.Select(entity =>
            {
                progressEntities.TryGetValue(entity.Id, out var progress);
                var domainProgress = progress is null ? null : ToDomain(progress);
                var external = LessonReference.TryParseExternal(entity.ProviderAssetReference, out var provider, out var externalId);
                var thumbnailUrl = external && provider == VideoProvider.YouTube
                    ? $"https://i.ytimg.com/vi/{externalId}/hqdefault.jpg"
                    : CatalogVideoId(entity.ProviderAssetReference) is Guid videoId && thumbnails.TryGetValue(videoId, out var changedAt)
                        ? $"/api/learning/lessons/{entity.Id:D}/thumbnail?v={changedAt.ToUnixTimeMilliseconds()}"
                        : null;
                return new LearningLessonProgress(
                    entity.Id,
                    entity.Title,
                    entity.Description,
                    entity.Position,
                    entity.DurationMilliseconds,
                    domainProgress?.LastPlaybackPositionMilliseconds ?? 0,
                    domainProgress?.WatchedPercentage ?? 0,
                    domainProgress?.IsCompleted ?? false,
                    domainProgress?.CompletedAt,
                    entity.SectionTitle,
                    domainProgress?.WatchedMilliseconds ?? 0,
                    entity.IsBonus,
                    external ? provider.ToString() : null,
                    external ? externalId : null,
                    thumbnailUrl);
            }).ToArray();

            // extras are listed in their place but never counted
            var counted = lessons.Where(lesson => !lesson.IsBonus).ToArray();
            var totalDuration = counted.Sum(lesson => lesson.DurationMilliseconds);
            var watchedDuration = counted.Sum(lesson => lesson.WatchedMilliseconds);
            var completed = counted.Count(lesson => lesson.IsCompleted);
            var hasSipat = sipats.TryGetValue(trackEntity.SipatEventId, out var sipat);
            var card = new LearningTrackCard(
                trackEntity.Id,
                trackEntity.SipatEventId,
                trackEntity.Title,
                trackEntity.Description,
                revision.RevisionNumber,
                counted.Length,
                completed,
                counted.Length > 0 && completed == counted.Length
                    ? 100
                    : totalDuration == 0 ? 0 : Math.Min(99, (int)(watchedDuration * 100m / totalDuration)),
                revisionsWithCover.Contains(revisionId) ? $"/api/learning/tracks/{trackId:D}/cover?v={revisionId:N}" : null,
                trackEntity.DayTitle,
                trackEntity.DayPosition,
                trackEntity.CoursePosition,
                trackEntity.DayDate,
                totalDuration,
                hasSipat ? sipat!.Title : null,
                hasSipat ? sipat!.StartsAt : null,
                hasSipat ? sipat!.Status.ToString() : null,
                hasSipat ? sipat!.EndsAt : null,
                hasSipat && sipat!.HasCover
                    ? $"/api/learning/tracks/{trackId:D}/training-cover?v={sipat.Cover?.ToUnixTimeMilliseconds() ?? 0}"
                    : null,
                trackEntity.OpensOn);
            experiences.Add(new LearningExperience(card, lessons));
        }

        return experiences;
    }

    public async Task<LearningLessonContext?> FindAssignedLessonAsync(
        TenantId tenantId,
        Guid participantId,
        Guid trackId,
        Guid lessonId,
        CancellationToken cancellationToken)
    {
        // assignment, Day and lesson in one query: this runs on every save while a video plays
        var tenant = tenantId.Value;
        return await (
                from assignment in dbContext.LearningAssignments.AsNoTracking()
                join track in dbContext.LearningTracks.AsNoTracking() on assignment.TrackId equals track.Id
                join item in dbContext.LearningLessons.AsNoTracking() on track.CurrentRevisionId equals (Guid?)item.RevisionId
                where assignment.TenantId == tenant &&
                      assignment.ParticipantId == participantId &&
                      assignment.TrackId == trackId &&
                      assignment.RevokedAt == null &&
                      track.TenantId == tenant &&
                      item.TenantId == tenant &&
                      item.TrackId == trackId &&
                      item.Id == lessonId
                // and when its training ends, for the participant's side to leave out one that ended
                select new LearningLessonContext(trackId, item.RevisionId, item.Id, item.ProviderAssetReference, item.DurationMilliseconds,
                    item.IsBonus, track.OpensOn, dbContext.SipatEvents.Where(training => training.Id == track.SipatEventId)
                        .Select(training => (DateTimeOffset?)training.EndsAt).FirstOrDefault()))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<LearningProgress?> FindProgressAsync(
        TenantId tenantId,
        Guid participantId,
        Guid lessonId,
        CancellationToken cancellationToken,
        bool holdRow = false)
    {
        var rows = holdRow ? dbContext.LearningProgress.FromSqlInterpolated(
            $"""SELECT * FROM learning."LearningProgress" WHERE "TenantId" = {tenantId.Value} AND "ParticipantId" = {participantId} AND "LessonId" = {lessonId} FOR UPDATE""")
            : dbContext.LearningProgress;
        var entity = await rows.AsNoTracking().SingleOrDefaultAsync(
            progress =>
                progress.TenantId == tenantId.Value &&
                progress.ParticipantId == participantId &&
                progress.LessonId == lessonId,
            cancellationToken);
        return entity is null ? null : ToDomain(entity);
    }

    public async Task<bool> TryAddProgressAsync(LearningProgress progress, CancellationToken cancellationToken)
    {
        var entity = ToEntity(progress);
        // ON CONFLICT waits for a concurrent insert of the same lesson to finish, then skips
        var inserted = await dbContext.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO learning."LearningProgress" ("Id", "TenantId", "ParticipantId", "TrackId", "RevisionId", "LessonId",
                "DurationMilliseconds", "CompletionThresholdPercent", "LastPlaybackPositionMilliseconds", "WatchedRangesJson",
                "FirstStartedAt", "LastAccessedAt", "CompletedAt")
            VALUES ({entity.Id}, {entity.TenantId}, {entity.ParticipantId}, {entity.TrackId}, {entity.RevisionId}, {entity.LessonId},
                {entity.DurationMilliseconds}, {entity.CompletionThresholdPercent}, {entity.LastPlaybackPositionMilliseconds},
                {entity.WatchedRangesJson}, {entity.FirstStartedAt}, {entity.LastAccessedAt}, {entity.CompletedAt})
            ON CONFLICT ("TenantId", "ParticipantId", "LessonId") DO NOTHING
            """, cancellationToken);
        return inserted == 1;
    }

    public Task SaveProgressAsync(LearningProgress progress, CancellationToken cancellationToken)
    {
        // The caller has just read this row (FindProgressAsync): update it by its key without
        // reading it again. Zero rows updated fails the save, as the old "not found" did.
        var entity = dbContext.LearningProgress.Local.FirstOrDefault(item => item.Id == progress.Id);
        if (entity is null)
        {
            entity = new LearningProgressEntity { Id = progress.Id };
            dbContext.LearningProgress.Attach(entity);
        }

        CopyProgress(progress, entity);
        var entry = dbContext.Entry(entity);
        entry.Property(item => item.LastPlaybackPositionMilliseconds).IsModified = true;
        entry.Property(item => item.WatchedRangesJson).IsModified = true;
        entry.Property(item => item.LastAccessedAt).IsModified = true;
        entry.Property(item => item.CompletedAt).IsModified = true;
        return Task.CompletedTask;
    }

    private async Task<LearningTrackRevision> ToDomainAsync(
        LearningTrackRevisionEntity entity,
        CancellationToken cancellationToken)
    {
        var lessonEntities = await dbContext.LearningLessons.AsNoTracking()
            .OfCompany(entity.TenantId).Where(lesson => lesson.RevisionId == entity.Id)
            .OrderBy(lesson => lesson.Position)
            .ToListAsync(cancellationToken);
        var lessons = lessonEntities.Select(ToDomain).ToArray();
        var result = LearningTrackRevision.Reconstitute(
            entity.Id,
            entity.TrackId,
            new TenantId(entity.TenantId),
            entity.RevisionNumber,
            entity.CreatedAt,
            entity.PublishedAt,
            lessons);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Learning revision {entity.Id:D} has invalid persisted data: {result.Error.Code}.");
        }

        return result.Value;
    }

    /// <summary>The video of the library a lesson plays, when it is one of ours ("catalog:{id}").</summary>
    private static Guid? CatalogVideoId(string reference) =>
        reference.StartsWith("catalog:", StringComparison.Ordinal) && Guid.TryParse(reference["catalog:".Length..], out var id)
            ? id
            : null;

    private static LearningTrack ToDomain(LearningTrackEntity entity)
    {
        var result = LearningTrack.Reconstitute(
            entity.Id,
            new TenantId(entity.TenantId),
            entity.SipatEventId,
            entity.Title,
            entity.Description,
            entity.CurrentRevisionId,
            entity.CreatedAt);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Learning track {entity.Id:D} has invalid persisted data: {result.Error.Code}.");
        }

        return result.Value;
    }

    private static LearningLesson ToDomain(LearningLessonEntity entity)
    {
        var result = LearningLesson.Reconstitute(
            entity.Id,
            entity.Title,
            entity.Description,
            entity.ProviderAssetReference,
            entity.DurationMilliseconds,
            entity.Position,
            entity.IsBonus);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Learning lesson {entity.Id:D} has invalid persisted data: {result.Error.Code}.");
        }

        return result.Value;
    }

    private static LearningProgress ToDomain(LearningProgressEntity entity)
    {
        var ranges = JsonSerializer.Deserialize<WatchedRange[]>(entity.WatchedRangesJson) ?? [];
        var result = LearningProgress.Reconstitute(
            entity.Id,
            new TenantId(entity.TenantId),
            entity.ParticipantId,
            entity.TrackId,
            entity.RevisionId,
            entity.LessonId,
            entity.DurationMilliseconds,
            entity.CompletionThresholdPercent,
            entity.LastPlaybackPositionMilliseconds,
            entity.FirstStartedAt,
            entity.LastAccessedAt,
            entity.CompletedAt,
            ranges);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Learning progress {entity.Id:D} has invalid persisted data: {result.Error.Code}.");
        }

        return result.Value;
    }

    private static LearningTrackEntity ToEntity(LearningTrack track) =>
        new()
        {
            Id = track.Id,
            TenantId = track.TenantId.Value,
            SipatEventId = track.SipatEventId,
            Title = track.Title,
            Description = track.Description,
            CurrentRevisionId = track.CurrentRevisionId,
            CreatedAt = track.CreatedAt
        };

    private static LearningTrackRevisionEntity ToEntity(LearningTrackRevision revision) =>
        new()
        {
            Id = revision.Id,
            TenantId = revision.TenantId.Value,
            TrackId = revision.TrackId,
            RevisionNumber = revision.RevisionNumber,
            Status = revision.Status.ToString(),
            CreatedAt = revision.CreatedAt,
            PublishedAt = revision.PublishedAt
        };

    private static LearningLessonEntity ToEntity(
        LearningLesson lesson,
        TenantId tenantId,
        Guid trackId,
        Guid revisionId) =>
        new()
        {
            Id = lesson.Id,
            TenantId = tenantId.Value,
            TrackId = trackId,
            RevisionId = revisionId,
            Title = lesson.Title,
            Description = lesson.Description,
            ProviderAssetReference = lesson.ProviderAssetReference,
            DurationMilliseconds = lesson.DurationMilliseconds,
            Position = lesson.Position,
            IsBonus = lesson.IsBonus
        };

    private static LearningAssignmentEntity ToEntity(LearningAssignment assignment) =>
        new()
        {
            Id = assignment.Id,
            TenantId = assignment.TenantId.Value,
            TrackId = assignment.TrackId,
            ParticipantId = assignment.ParticipantId,
            AssignedAt = assignment.AssignedAt,
            RevokedAt = assignment.RevokedAt
        };

    private static LearningProgressEntity ToEntity(LearningProgress progress)
    {
        var entity = new LearningProgressEntity();
        CopyProgress(progress, entity);
        entity.Id = progress.Id;
        entity.TenantId = progress.TenantId.Value;
        entity.ParticipantId = progress.ParticipantId;
        entity.TrackId = progress.TrackId;
        entity.RevisionId = progress.RevisionId;
        entity.LessonId = progress.LessonId;
        entity.DurationMilliseconds = progress.DurationMilliseconds;
        entity.CompletionThresholdPercent = progress.CompletionThresholdPercent;
        entity.FirstStartedAt = progress.FirstStartedAt;
        return entity;
    }

    private static void CopyProgress(LearningProgress progress, LearningProgressEntity entity)
    {
        entity.LastPlaybackPositionMilliseconds = progress.LastPlaybackPositionMilliseconds;
        entity.WatchedRangesJson = JsonSerializer.Serialize(progress.WatchedRanges);
        entity.LastAccessedAt = progress.LastAccessedAt;
        entity.CompletedAt = progress.CompletedAt;
    }
}
