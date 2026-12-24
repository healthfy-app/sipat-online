using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>What makes the days of a SIPAT valid: each has a title, from one to ten videos that exist, and games that exist.</summary>
public sealed class ProgramDayRules(IVideoLibraryReads library, IGameReads games)
{
    /// <param name="allowEmptyDays">A draft may keep a day empty (the video editor fills it); publishing checks again without this.</param>
    public async Task<Result<IReadOnlyList<ProgramDay>>> CleanAsync(
        IReadOnlyList<ProgramDay>? days, CancellationToken cancellationToken, bool allowEmptyDays = false)
    {
        if (days is null || days.Count is 0 or > ProgramLimits.MaximumDays) return ProgramDayErrors.CountInvalid;

        // the videos and games of every day are read at once; a day that has too many is refused below before they are needed
        var videos = (await library.FindManyAsync(IdsOf(days, day => day.VideoIds, ProgramLimits.MaximumVideosPerDay), cancellationToken))
            .ToDictionary(video => video.Id);
        var gamesExist = await games.AllExistAsync(IdsOf(days, day => day.GameIds, ProgramLimits.MaximumGamesPerDay), cancellationToken);

        var cleaned = new List<ProgramDay>(days.Count);
        foreach (var day in days.Select(day => day.Tidied()))
        {
            if (day.Refuse(videos, allowEmptyDays) is { } refused) return refused;
            // all of them read at once; only when one is missing is each day asked again, to say which day it is
            if (!gamesExist && !await games.AllExistAsync(day.GameIds, cancellationToken)) return ProgramDayErrors.GameNotFound(day.Title);
            cleaned.Add(day);
        }

        return cleaned.Select(day => day.Id).Distinct().Count() == cleaned.Count
            ? Result<IReadOnlyList<ProgramDay>>.Success(cleaned)
            : ProgramDayErrors.Repeated;
    }

    private static HashSet<Guid> IdsOf(IReadOnlyList<ProgramDay> days, Func<ProgramDay, IReadOnlyList<Guid>> idsOf, int most) =>
        days.Select(idsOf).Where(ids => ids.Count <= most).SelectMany(ids => ids).ToHashSet();
}
