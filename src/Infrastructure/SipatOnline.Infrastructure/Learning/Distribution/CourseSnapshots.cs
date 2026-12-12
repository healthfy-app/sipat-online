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

/// <summary>What a course delivers to a day: its games checked and frozen, and which of its videos count.</summary>
public sealed class CourseSnapshots(IGameModuleStore modules)
{
    /// <summary>The name of the course lesson ("Aula") each video sits in.</summary>
    public static Dictionary<Guid, string> SectionTitles(PlatformCourse course) =>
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
                return DistributionErrors.Failure<LearningContentSnapshot>("learning.activity_invalid", "Revise os jogos e perguntas antes de associar este curso.");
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
    public static bool IsBonus(PlatformCourseVideo video) => CatalogVideoKinds.IsBonus(video);

    public static bool HasHouseVideo(IReadOnlyList<PlatformCourseVideo> videos) => videos.Any(video => !IsBonus(video));
}
