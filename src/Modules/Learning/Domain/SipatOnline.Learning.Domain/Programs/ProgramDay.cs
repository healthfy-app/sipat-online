using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Domain.Programs;

/// <summary>
/// One day of a training, as the board of days shows it: a title or slogan, an optional date, a main subject, the videos
/// picked for the day (in order) and the games, quizzes or forms.
/// <paramref name="Id"/> is stable across edits, so publishing the training again finds the same day.
/// <paramref name="GamePlaces"/>: where each game opens in the day. Read from a training, as the participant gets it;
/// written by the board, where it puts each one (null, or a game left out: it stays as far from the first video as it was).
/// </summary>
public sealed record ProgramDay(
    Guid Id,
    string Title,
    DateOnly? Date,
    string? Subject,
    IReadOnlyList<Guid> VideoIds,
    IReadOnlyList<Guid> GameIds,
    IReadOnlyList<ProgramGamePlace>? GamePlaces = null)
{
    /// <summary>
    /// The day as it is kept: an id of its own (the one it has, across edits), its texts without spaces around them, and
    /// the places of its own games only.
    /// </summary>
    public ProgramDay Tidied() => this with
    {
        Id = Id == Guid.Empty ? Guid.NewGuid() : Id,
        Title = Title.Trim(),
        Subject = string.IsNullOrWhiteSpace(Subject) ? null : Subject.Trim(),
        GamePlaces = GamePlaces?.Where(place => GameIds.Contains(place.GameId)).ToArray(),
    };

    /// <summary>Why it cannot be kept, or null: its texts fit, its videos are in the library, ready and once each, and so are its games.</summary>
    /// <param name="library">The videos of the day that exist.</param>
    /// <param name="mayBeEmpty">Whether it may wait for its videos.</param>
    public DomainError? Refuse(IReadOnlyDictionary<Guid, PlatformCourseVideo> library, bool mayBeEmpty)
    {
        if (Title.Length is 0 or > ProgramLimits.MaximumDayTitleLength) return ProgramDayErrors.TitleInvalid;
        if (Subject is { Length: > ProgramLimits.MaximumSubjectLength }) return ProgramDayErrors.SubjectInvalid(Title);
        if ((VideoIds.Count == 0 && !mayBeEmpty) || VideoIds.Count > ProgramLimits.MaximumVideosPerDay) return ProgramDayErrors.VideosInvalid(Title);
        if (VideoIds.Distinct().Count() != VideoIds.Count) return ProgramDayErrors.VideoRepeated(Title);
        foreach (var videoId in VideoIds)
        {
            if (library.GetValueOrDefault(videoId) is not { } video) return ProgramDayErrors.VideoNotFound(Title);
            if (video.Status != PlatformVideoStatus.Ready) return ProgramDayErrors.VideoProcessing(video.Title);
        }

        return GameIds.Count > ProgramLimits.MaximumGamesPerDay || GameIds.Distinct().Count() != GameIds.Count
            ? ProgramDayErrors.GamesInvalid(Title)
            : null;
    }

    /// <summary>The same day without these games.</summary>
    public ProgramDay Without(IReadOnlyCollection<Guid> games) => this with
    {
        GameIds = [.. GameIds.Where(id => !games.Contains(id))],
        GamePlaces = GamePlaces?.Where(place => !games.Contains(place.GameId)).ToArray(),
    };
}
