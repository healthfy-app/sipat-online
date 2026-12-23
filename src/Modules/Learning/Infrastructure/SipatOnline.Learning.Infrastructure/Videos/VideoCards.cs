using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Contracts;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The videos of many companies at once, kept to the companies asked about.</summary>
public sealed class VideoCards(PlatformDbContext db, ISampleVideos samples) : IVideoCards
{
    public async Task<IReadOnlyDictionary<string, VideoCard>> OfAsync(
        IReadOnlyCollection<string> references, IReadOnlyCollection<Guid>? companyIds, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        var asked = references.Distinct().ToArray();
        var titles = await db.LearningLessons.AsNoTracking().InScope(Scope(companyIds))
            .Where(lesson => asked.Contains(lesson.ProviderAssetReference))
            .GroupBy(lesson => lesson.ProviderAssetReference)
            .Select(group => new { group.Key, Title = group.Max(lesson => lesson.Title) })
            .ToDictionaryAsync(item => item.Key, item => item.Title, cancellationToken);
        var libraryIds = asked.Select(LessonReference.LibraryVideo).OfType<Guid>().ToArray();
        var library = await db.PlatformCourseVideos.AsNoTracking().Where(video => libraryIds.Contains(video.Id))
            .Select(video => new LibraryLook(video.Id, video.Title, video.Provider, video.ThumbnailContentType == null ? null : video.ThumbnailUpdatedAt))
            .ToDictionaryAsync(video => video.Id, cancellationToken);
        return asked.ToDictionary(reference => reference, reference => VideoLook.Card(
            reference,
            LessonReference.LibraryVideo(reference) is { } id ? library.GetValueOrDefault(id) : null,
            titles.GetValueOrDefault(reference),
            samples.AddressOf(reference)));
    }

    public async Task<IReadOnlyDictionary<string, int>> WatchersAsync(IReadOnlyCollection<Guid>? companyIds, CancellationToken cancellationToken)
    {
        using var across = db.AcrossCompanies();
        // anyone with progress on a lesson of the video
        return await (from progress in db.LearningProgress.AsNoTracking()
                      join lesson in db.LearningLessons.AsNoTracking().InScope(Scope(companyIds)) on progress.LessonId equals lesson.Id
                      group progress.ParticipantId by lesson.ProviderAssetReference into watchers
                      select new { Reference = watchers.Key, People = watchers.Distinct().Count() })
            .ToDictionaryAsync(item => item.Reference, item => item.People, cancellationToken);
    }

    private static CompanyScope Scope(IReadOnlyCollection<Guid>? companyIds) => companyIds is null ? CompanyScope.Every : CompanyScope.Of(companyIds);
}
