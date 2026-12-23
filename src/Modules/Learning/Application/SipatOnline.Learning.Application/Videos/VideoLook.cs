using SipatOnline.Learning.Contracts;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Videos;

/// <summary>How a video looks to who is not watching it.</summary>
public static class VideoLook
{
    /// <summary>
    /// The card of a video. Without a picture, a frame of the video itself is shown: of our own file, or of the sample the
    /// demonstration plays (<paramref name="sample"/>).
    /// </summary>
    public static VideoCard Card(string reference, LibraryLook? library, string? lessonTitle, string? sample)
    {
        LessonReference.TryParseExternal(reference, out var provider, out _);
        return new VideoCard(
            library?.Title ?? lessonTitle,
            provider.ToString(),
            ExternalPicture(reference) ?? (library?.PictureUpdatedAt is { } changedAt ? VideoAddresses.Picture(library.Id, changedAt) : null),
            (library?.Provider == nameof(VideoProvider.Sipat) ? VideoAddresses.File(library.Id) : null) ?? sample);
    }

    /// <summary>The picture YouTube keeps of its own videos; null for any other video (Vimeo gives none without being asked).</summary>
    public static string? ExternalPicture(string reference) =>
        LessonReference.TryParseExternal(reference, out var provider, out var externalId) && provider == VideoProvider.YouTube
            ? $"https://i.ytimg.com/vi/{externalId}/hqdefault.jpg"
            : null;
}
