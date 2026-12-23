using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Catalog;

public interface ISipatProgramStore
{
    Task<IReadOnlyList<SipatProgram>> ListAsync(CancellationToken cancellationToken);

    Task<SipatProgram?> FindAsync(Guid programId, CancellationToken cancellationToken);

    Task AddAsync(SipatProgram program, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(SipatProgram program, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid programId, CancellationToken cancellationToken);
}

public sealed class SipatProgramService(
    CatalogAccess access,
    ISipatProgramStore programStore,
    IVideoLibraryReads library,
    IGameModuleStore gameStore,
    IApplicationUnitOfWork unitOfWork)
{
    public async Task<Result<IReadOnlyList<SipatProgram>>> ListAsync(CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        return permission.IsSuccess
            ? Result<IReadOnlyList<SipatProgram>>.Success(await programStore.ListAsync(cancellationToken))
            : Result<IReadOnlyList<SipatProgram>>.Failure(permission.Error);
    }

    public async Task<Result<SipatProgram>> CreateAsync(
        string? title, IReadOnlyList<ProgramDay>? days, CancellationToken cancellationToken)
    {
        var validated = await ValidateAsync(title, days, cancellationToken);
        if (!validated.IsSuccess) return Result<SipatProgram>.Failure(validated.Error);

        var program = new SipatProgram(Guid.NewGuid(), validated.Value.Title, validated.Value.Days, access.Now);
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await programStore.AddAsync(program, cancellationToken);
        await WriteAuditAsync("learning.program.created", program.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<SipatProgram>.Success(program);
    }

    public async Task<Result<SipatProgram>> UpdateAsync(
        Guid programId, string? title, IReadOnlyList<ProgramDay>? days, CancellationToken cancellationToken)
    {
        var validated = await ValidateAsync(title, days, cancellationToken);
        if (!validated.IsSuccess) return Result<SipatProgram>.Failure(validated.Error);

        var existing = await programStore.FindAsync(programId, cancellationToken);
        if (existing is null) return SipatProgramErrors.NotFound;

        var program = existing with { Title = validated.Value.Title, Days = validated.Value.Days };
        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await programStore.UpdateAsync(program, cancellationToken)) return SipatProgramErrors.NotFound;
        await WriteAuditAsync("learning.program.updated", program.Id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<SipatProgram>.Success(program);
    }

    public async Task<Result<bool>> DeleteAsync(Guid programId, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return permission;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await programStore.DeleteAsync(programId, cancellationToken)) return SipatProgramErrors.NotFound;
        await WriteAuditAsync("learning.program.deleted", programId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    private async Task<Result<(string Title, IReadOnlyList<ProgramDay> Days)>> ValidateAsync(
        string? title, IReadOnlyList<ProgramDay>? days, CancellationToken cancellationToken)
    {
        var permission = access.Operation();
        if (!permission.IsSuccess) return Result<(string, IReadOnlyList<ProgramDay>)>.Failure(permission.Error);

        var normalizedTitle = title?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedTitle) || normalizedTitle.Length > ProgramLimits.MaximumTitleLength)
            return SipatProgramErrors.TitleInvalid;

        var cleaned = await ProgramDayRules.CleanAsync(days, library, gameStore, cancellationToken);
        if (!cleaned.IsSuccess) return Result<(string, IReadOnlyList<ProgramDay>)>.Failure(cleaned.Error);

        return Result<(string, IReadOnlyList<ProgramDay>)>.Success((normalizedTitle, cleaned.Value));
    }

    private Task WriteAuditAsync(string action, Guid programId, CancellationToken cancellationToken) =>
        access.WriteAsync(action, "sipat_program", programId, cancellationToken);
}

/// <summary>What makes the days of a SIPAT valid: each has a title, from one to ten videos that exist, and games that exist.</summary>
public static class ProgramDayRules
{
    public static async Task<Result<IReadOnlyList<ProgramDay>>> CleanAsync(
        IReadOnlyList<ProgramDay>? days, IVideoLibraryReads library, IGameModuleStore gameStore, CancellationToken cancellationToken,
        bool allowEmptyDays = false)
    {
        if (days is null || days.Count is 0 or > ProgramLimits.MaximumDays)
            return SipatProgramErrors.DaysInvalid;

        // the videos and games of every day are read at once; a day that has too many is refused below before they are needed
        var videosOf = (await library.FindManyAsync(days.Select(day => day.VideoIds ?? [])
            .Where(ids => ids.Count <= ProgramLimits.MaximumVideosPerDay).SelectMany(ids => ids).ToHashSet(), cancellationToken)).ToDictionary(video => video.Id);
        var allGames = days.Select(day => day.GameIds ?? []).Where(ids => ids.Count <= ProgramLimits.MaximumGamesPerDay).SelectMany(ids => ids).ToHashSet();
        var gamesExist = await gameStore.AllExistAsync(allGames, cancellationToken);

        var cleaned = new List<ProgramDay>(days.Count);
        foreach (var day in days)
        {
            var dayTitle = day.Title?.Trim();
            if (string.IsNullOrWhiteSpace(dayTitle) || dayTitle.Length > ProgramLimits.MaximumDayTitleLength)
                return SipatProgramErrors.DayTitleInvalid;

            var subject = string.IsNullOrWhiteSpace(day.Subject) ? null : day.Subject.Trim();
            if (subject is { Length: > ProgramLimits.MaximumSubjectLength })
                return SipatProgramErrors.SubjectInvalid(dayTitle);

            var videoIds = day.VideoIds ?? [];
            // a draft may keep a day empty (the video editor fills it); publishing checks again without this
            if ((videoIds.Count == 0 && !allowEmptyDays) || videoIds.Count > ProgramLimits.MaximumVideosPerDay)
                return SipatProgramErrors.DayVideosInvalid(dayTitle);
            if (videoIds.Distinct().Count() != videoIds.Count)
                return SipatProgramErrors.VideoRepeated(dayTitle);
            foreach (var videoId in videoIds)
            {
                if (videosOf.GetValueOrDefault(videoId) is not { } video)
                    return SipatProgramErrors.VideoNotFound(dayTitle);
                if (video.Status != PlatformVideoStatus.Ready)
                    return SipatProgramErrors.VideoProcessing(video.Title);
            }

            var gameIds = day.GameIds ?? [];
            if (gameIds.Count > ProgramLimits.MaximumGamesPerDay || gameIds.Distinct().Count() != gameIds.Count)
                return SipatProgramErrors.DayGamesInvalid(dayTitle);
            // all of them read at once; only when one is missing is each day asked again, to say which day it is
            if (!gamesExist && !await gameStore.AllExistAsync(gameIds.ToArray(), cancellationToken))
                return SipatProgramErrors.GameNotFound(dayTitle);

            // a day keeps its id across edits; a new day gets one here. The board's places go along, for its games only
            var places = day.GamePlaces?.Where(place => gameIds.Contains(place.GameId)).ToArray();
            cleaned.Add(new ProgramDay(day.Id == Guid.Empty ? Guid.NewGuid() : day.Id, dayTitle, day.Date, subject, videoIds.ToArray(), gameIds.ToArray(), places));
        }

        if (cleaned.Select(day => day.Id).Distinct().Count() != cleaned.Count)
            return SipatProgramErrors.DayRepeated;

        return Result<IReadOnlyList<ProgramDay>>.Success(cleaned);
    }
}
