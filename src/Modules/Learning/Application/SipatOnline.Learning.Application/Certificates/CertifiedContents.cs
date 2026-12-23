using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The contents of a training as its certificate tells them.</summary>
/// <param name="Total">How many there are.</param>
/// <param name="Completed">The ones the person concluded.</param>
/// <param name="Basis">The version of each content the certificate was given for.</param>
public sealed record CertifiedContents(
    int Total, int Completed, long DurationMilliseconds, bool IsDemonstration, string Basis, IReadOnlyList<string> Titles)
{
    /// <param name="lessons">The videos of each version.</param>
    /// <param name="days">The contents as they were delivered, with what the person watched of each.</param>
    /// <param name="demonstration">Whatever the videos are, the certificate is a demonstration (<see cref="CertificateSettings"/>).</param>
    public static CertifiedContents Of(IReadOnlyList<CertifiedContent> contents, ILookup<Guid, CertifiedLesson> lessons,
        IReadOnlyDictionary<Guid, DeliveredDay> days, bool demonstration)
    {
        var videos = contents.SelectMany(content => content.RevisionId is { } revision ? lessons[revision] : []).ToArray();
        return new CertifiedContents(
            contents.Count,
            contents.Count(content => CertificateRules.IsDone(Watched(days.GetValueOrDefault(content.TrackId)))),
            CertificateRules.Duration(videos.Select(video => (video.IsBonus, video.DurationMilliseconds))),
            demonstration || CertificateRules.IsDemonstration(videos.Select(video => video.ProviderAssetReference)),
            string.Join(";", contents.Select(content => $"{content.TrackId:D}:{content.RevisionId:D}").Order()),
            CertificateRules.Contents(contents.Select(content => (content.DayPosition, content.DayDate, content.CoursePosition, content.Title))));
    }

    private static IEnumerable<(bool IsBonus, bool IsCompleted)> Watched(DeliveredDay? day) =>
        day?.Lessons.Select(lesson => (lesson.IsBonus, lesson.Progress?.IsCompleted ?? false)) ?? [];
}
