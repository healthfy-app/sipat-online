using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.SipatPrograms;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.SipatPrograms;

/// <summary>The ready programs, each with its days as JSON: a program is read and written whole.</summary>
public sealed class EfSipatProgramStore(PlatformDbContext db) : ISipatProgramStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<SipatProgram>> ListAsync(CancellationToken cancellationToken)
    {
        var programs = await db.SipatPrograms.AsNoTracking()
            .OrderBy(program => program.Title).ThenBy(program => program.Id)
            .ToListAsync(cancellationToken);
        return programs.Select(ToDomain).ToArray();
    }

    public async Task<SipatProgram?> FindAsync(Guid programId, CancellationToken cancellationToken) =>
        await db.SipatPrograms.AsNoTracking().SingleOrDefaultAsync(item => item.Id == programId, cancellationToken) is { } program
            ? ToDomain(program)
            : null;

    public async Task AddAsync(SipatProgram program, CancellationToken cancellationToken)
    {
        db.SipatPrograms.Add(new SipatProgramEntity
        {
            Id = program.Id,
            Title = program.Title,
            DaysJson = JsonSerializer.Serialize(program.Days, Json),
            CreatedAt = program.CreatedAt
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(SipatProgram program, CancellationToken cancellationToken)
    {
        var entity = await db.SipatPrograms.SingleOrDefaultAsync(item => item.Id == program.Id, cancellationToken);
        if (entity is null) return false;
        entity.Title = program.Title;
        entity.DaysJson = JsonSerializer.Serialize(program.Days, Json);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid programId, CancellationToken cancellationToken)
    {
        var entity = await db.SipatPrograms.SingleOrDefaultAsync(item => item.Id == programId, cancellationToken);
        if (entity is null) return false;
        db.SipatPrograms.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <summary>A program kept before its days had games, or videos, has none.</summary>
    private static SipatProgram ToDomain(SipatProgramEntity entity) => new(
        entity.Id,
        entity.Title,
        (JsonSerializer.Deserialize<IReadOnlyList<ProgramDay>>(entity.DaysJson, Json) ?? [])
            .Select(day => day with { VideoIds = day.VideoIds ?? [], GameIds = day.GameIds ?? [] })
            .ToArray(),
        entity.CreatedAt);
}
