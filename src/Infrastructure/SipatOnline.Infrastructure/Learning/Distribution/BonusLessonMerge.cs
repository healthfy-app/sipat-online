using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

public sealed class BonusLessonMerge(PlatformDbContext db, CourseSnapshots snapshots, TimeProvider clock)
{
    /// <summary>
    /// Brings to a track people already follow only the extras added to or taken out of its course, and the YouTube or
    /// Vimeo extras that now have their length and start to count. Every house lesson
    /// keeps its row (id, progress, completion, certificate), extras are matched by their link, and the answers given
    /// to the games in the middle of a house video follow that video to its new place. Anything else (a house video
    /// added, removed or moved, other games, nothing changed at all) is not for this: it touches nothing and returns false.
    /// </summary>
    public async Task<bool> MergeAsync(LearningTrackEntity track, Guid revisionId, PlatformCourse course, CancellationToken token)
    {
        var tenantId = track.TenantId;
        var old = (await db.LearningLessons.OfCompany(tenantId).Where(item => item.RevisionId == revisionId).ToListAsync(token))
            .OrderBy(item => item.Position).ToList();
        var next = course.Videos;
        var oldReferences = old.Select(item => item.ProviderAssetReference).ToArray();
        var nextReferences = next.Select(LessonReference.For).ToArray();
        if (old.Count == 0) return false;
        if (oldReferences.Distinct().Count() != old.Count || nextReferences.Distinct().Count() != next.Count) return false;
        if (old.Any(item => item.IsBonus && !LessonReference.IsBonus(item.ProviderAssetReference))) return false;
        // a YouTube or Vimeo extra that now has its length starts to count: it keeps its row and becomes a house lesson
        var promoted = next.Where(video => !CourseSnapshots.IsBonus(video))
            .Select(LessonReference.For)
            .Where(reference => old.Any(item => item.IsBonus && item.ProviderAssetReference == reference))
            .ToHashSet();
        if (oldReferences.SequenceEqual(nextReferences) && promoted.Count == 0) return false;
        var oldHouse = Enumerable.Range(0, old.Count).Where(index => !old[index].IsBonus).ToArray();
        var nextHouse = Enumerable.Range(0, next.Count)
            .Where(index => !CourseSnapshots.IsBonus(next[index]) && !promoted.Contains(nextReferences[index])).ToArray();
        if (!oldHouse.Select(index => oldReferences[index]).SequenceEqual(nextHouse.Select(index => nextReferences[index]))) return false;

        var nextIndex = Enumerable.Range(0, next.Count).ToDictionary(index => nextReferences[index]);
        var removed = old.Where(item => !nextIndex.ContainsKey(item.ProviderAssetReference)).ToArray();
        var removedIds = removed.Select(item => item.Id).ToArray();
        if (await db.LearningProgress.AnyAsync(item => item.TenantId == tenantId && removedIds.Contains(item.LessonId), token)) return false;

        // the answers are kept by the place of the game, so the games must be the very same ones
        var snapshot = await snapshots.CreateSnapshotAsync(course, token);
        if (!snapshot.IsSuccess) return false;
        var stored = await db.LearningContentSnapshots.SingleOrDefaultAsync(item => item.TenantId == tenantId && item.RevisionId == revisionId, token);
        if (stored is null) return false;
        var previous = JsonSerializer.Deserialize<LearningContentSnapshot>(stored.ContentJson, EfLearningEngagementStore.JsonOptions);
        if (previous?.Placements is null || previous.Videos is null || previous.Videos.Count != old.Count
            || previous.Videos.Any(item => item?.Checkpoints is null)) return false;
        if (previous.GamificationEnabled != snapshot.Value.GamificationEnabled
            || !previous.Placements.Select(item => item.ModuleId).SequenceEqual(snapshot.Value.Placements.Select(item => item.ModuleId))
            || next.Where(video => CourseSnapshots.IsBonus(video) || promoted.Contains(LessonReference.For(video))).Any(video => video.Checkpoints.Count > 0)
            || oldHouse.Where((index, house) => !previous.Videos[index].Checkpoints.SequenceEqual(snapshot.Value.Videos[nextHouse[house]].Checkpoints)).Any())
            return false;

        // only house videos have games in the middle, so every answer must belong to one of them
        var answered = await db.LearningActivityOutcomes.AsNoTracking()
            .OfCompany(tenantId).Where(item => item.RevisionId == revisionId && item.ActivityId.StartsWith(ActivityIds.CheckpointPrefix))
            .Select(item => item.ActivityId).Distinct().ToListAsync(token);
        if (answered.Any(id => ActivityIds.CheckpointLessonIndex(id) is not int index || !oldHouse.Contains(index))) return false;

        var scratch = LearningTrackRevision.CreateDraft(track.Id, new TenantId(tenantId), 1, clock.GetUtcNow()).Value;
        foreach (var video in next)
            if (!scratch.AddLesson(video.Title, null, LessonReference.For(video), video.DurationMilliseconds, CourseSnapshots.IsBonus(video)).IsSuccess) return false;
        var fresh = scratch.Lessons.OrderBy(item => item.Position).ToArray();
        var sections = CourseSnapshots.SectionTitles(course);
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
            var oldPrefix = $"{ActivityIds.CheckpointPrefix}{from}-";
            var newPrefix = $"{ActivityIds.CheckpointPrefix}{to}-";
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE learning."LearningActivityOutcomes"
                SET "ActivityId" = {newPrefix} || substr("ActivityId", {oldPrefix.Length + 1})
                WHERE "TenantId" = {tenantId} AND "RevisionId" = {revisionId} AND left("ActivityId", {oldPrefix.Length}) = {oldPrefix}
                """, token);
        }

        if (transaction is not null) await transaction.CommitAsync(token);
        return true;
    }
}
