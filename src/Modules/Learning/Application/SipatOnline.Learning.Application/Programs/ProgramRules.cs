using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>
/// The rules of the company's plan (sipatonline.com.br/plans.html) applied to the days: the videos are of the assuntos
/// its plan can use, the quiz at the end of each module is Diamante only, and so are the company's internal videos
/// (the assuntos that belong to it). Who builds the grid is decided at the door (PlanGate): the company from Prata on,
/// and the operation for any. On Bronze every training is the operation's, built for the company or taken ready and whole.
/// </summary>
public sealed class ProgramRules(IProgramPlan plan, IVideoLibraryReads library, IGameModuleStore games, BlockedVideos blockedVideos)
{
    /// <summary>The days as the plan has them: without games where it has none (they stay with the training, for when it does).</summary>
    public async Task<IReadOnlyList<ProgramDay>> InPlanAsync(IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken) =>
        await plan.HasGamesAsync(cancellationToken) ? days
            : days.Select(day => day with { GameIds = [], GamePlaces = [] }).ToArray();

    public async Task<Result<IReadOnlyList<ProgramDay>>> ApplyAsync(
        IReadOnlyList<ProgramDay>? days, CancellationToken cancellationToken, bool allowEmptyDays = false)
    {
        if (days is not null && !await plan.HasGamesAsync(cancellationToken))
            days = days.Select(day => day with { GameIds = [], GamePlaces = [] }).ToArray();

        var cleaned = AsInvalidDays(await ProgramDayRules.CleanAsync(days, library, games, cancellationToken, allowEmptyDays));
        if (!cleaned.IsSuccess) return cleaned;

        var blocked = await blockedVideos.ListAsync(cancellationToken);
        var outside = cleaned.Value.FirstOrDefault(day => day.VideoIds.Any(blocked.Contains));
        return outside is null ? cleaned
            : Result<IReadOnlyList<ProgramDay>>.Failure(ProgramErrors.SubjectNotAllowed(outside.Title));
    }

    /// <summary>A training holds each video once: the first one in two days, said by its name.</summary>
    public async Task<DomainError?> RepeatedAsync(IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken)
    {
        var repeated = days.SelectMany(day => day.VideoIds).GroupBy(id => id).FirstOrDefault(group => group.Count() > 1);
        if (repeated is null) return null;
        var video = await library.FindAsync(repeated.Key, cancellationToken);
        return ProgramErrors.RepeatedVideo(video?.Title);
    }

    /// <summary>The games of a training whose plan has none stay with it, out of everyone's reach: they are back when the plan has them.</summary>
    public async Task<IReadOnlyList<ProgramDay>> KeepGamesAsync(
        IReadOnlyList<ProgramDay> days, IReadOnlyDictionary<Guid, ProgramDay> before, CancellationToken cancellationToken) =>
        await plan.HasGamesAsync(cancellationToken) ? days
            : days.Select(day => before.TryGetValue(day.Id, out var same) ? day with { GameIds = same.GameIds, GamePlaces = same.GamePlaces } : day).ToArray();

    public async Task<Result<IReadOnlyList<ProgramDay>>> CleanTemplateAsync(IReadOnlyList<ProgramDay>? days, CancellationToken cancellationToken) =>
        AsInvalidDays(await ProgramDayRules.CleanAsync(days, library, games, cancellationToken, allowEmptyDays: true));

    /// <summary>The limit date has to reach the last day: a training runs past its days, never ends before them.</summary>
    public static Result<bool> Limit(IReadOnlyList<ProgramDay> days, DateOnly? endsOn)
    {
        var last = days.Where(day => day.Date is not null).Select(day => day.Date!.Value).DefaultIfEmpty().Max();
        return endsOn is { } limit && last != default && limit < last
            ? ProgramErrors.LimitBeforeLastDay
            : Result<bool>.Success(true);
    }

    /// <summary>
    /// In a training, a video or a game that no longer exists is a day filled in wrong: what was asked for, the training, is there.
    /// </summary>
    private static Result<IReadOnlyList<ProgramDay>> AsInvalidDays(Result<IReadOnlyList<ProgramDay>> days) =>
        days.IsSuccess ? days : days.Error with { Kind = ErrorKind.Validation };
}
