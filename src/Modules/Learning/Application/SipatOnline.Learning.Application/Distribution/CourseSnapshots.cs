using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Application.Distribution;

/// <summary>What a course delivers to a day: its games, checked and frozen, and what each video stops for.</summary>
public sealed class CourseSnapshots(IGameReads library)
{
    public async Task<Result<LearningContentSnapshot>> CreateSnapshotAsync(PlatformCourse course, CancellationToken token)
    {
        Guid[] ids =
        [
            .. course.Modules.Select(item => item.ModuleId)
                .Concat(course.Videos.SelectMany(item => item.Checkpoints).Select(item => item.ModuleId)).Distinct()
        ];
        var found = (await library.FindManyAsync(ids, token)).ToDictionary(game => game.Id);
        // in the order the day has them, however they were read: a day that did not change has to say the same of itself
        GameModule[] games = [.. ids.Select(id => found.GetValueOrDefault(id)).OfType<GameModule>().Where(game => game.IsReady)];
        if (games.Length < ids.Length) return DistributionErrors.ActivitiesInvalid;

        return Result<LearningContentSnapshot>.Success(new(
            // having games is enough: the old switch may not hide what the editor shows
            course.GamificationEnabled || games.Length > 0, games,
            course.Modules.Select(item => new SnapshotGame(item.ModuleId, item.AfterVideoCount)).ToArray(),
            course.Videos.Select(item => new SnapshotVideo(item.Id, item.Checkpoints)).ToArray()));
    }
}
