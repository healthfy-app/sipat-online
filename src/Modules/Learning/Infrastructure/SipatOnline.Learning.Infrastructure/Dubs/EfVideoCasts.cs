using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>The people of each video in PostgreSQL: one row a video.</summary>
public sealed class EfVideoCasts(PlatformDbContext db, TimeProvider clock) : IVideoCasts
{
    public async Task<VideoCast?> FindAsync(Guid videoId, CancellationToken cancellationToken) =>
        await db.PlatformVideoCasts.AsNoTracking().SingleOrDefaultAsync(cast => cast.VideoId == videoId, cancellationToken) is { } row
            ? new VideoCast(videoId, PeopleOf(row), TurnsOf(row))
            : null;

    public async Task KeepAsync(VideoCast cast, CancellationToken cancellationToken)
    {
        var row = await db.PlatformVideoCasts.SingleOrDefaultAsync(kept => kept.VideoId == cast.VideoId, cancellationToken);
        if (row is null) db.PlatformVideoCasts.Add(row = new PlatformVideoCastEntity { VideoId = cast.VideoId });

        row.PeopleJson = JsonSerializer.Serialize(cast.People.Select(person => new KeptPerson(person.Number, person.Role.Voice, person.Role.Place)));
        row.TurnsJson = JsonSerializer.Serialize(cast.Turns.Select(turn => new[] { Math.Round(turn.Start, 2), Math.Round(turn.End, 2), turn.Person }));
        row.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
    }

    private static IEnumerable<CastMember> PeopleOf(PlatformVideoCastEntity row) =>
        (JsonSerializer.Deserialize<List<KeptPerson>>(row.PeopleJson) ?? [])
            .Select(person => new CastMember(person.Number, new DubRole(person.Voice, person.Place)));

    private static List<SpeakingTurn> TurnsOf(PlatformVideoCastEntity row) =>
        (JsonSerializer.Deserialize<List<double[]>>(row.TurnsJson) ?? []).Select(turn => new SpeakingTurn(turn[0], turn[1], (int)turn[2])).ToList();

    private sealed record KeptPerson(int Number, string Voice, int Place);
}
