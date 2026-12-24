using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.DevelopmentData.LearningSample;

/// <summary>The training of the learning sample, whole or not at all. A lesson that changed in the code is published again.</summary>
public sealed class SampleTraining(PlatformDbContext db, DevelopmentTrainings trainings, TimeProvider clock)
{
    public async Task EnsureAsync(Guid companyId, Guid participantId, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        var trainingId = SampleTracks.IdIn(companyId, SampleTracks.Training);
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        await trainings.OpenAsync(trainingId, companyId, "SIPAT de aprendizagem",
            "Treinamento de referência para validar o acesso, a reprodução e o progresso.", now, token);
        foreach (var sample in SampleTracks.All)
        {
            var track = sample.In(companyId, trainingId);
            var stored = await trainings.FindTrackAsync(track, token);
            if (stored is null || !await trainings.PlaysAsync(stored, track.Lessons, token))
                await trainings.PublishAsync(track, stored, now, token);
            await trainings.AssignAsync(companyId, track.Id, participantId, now, token);
        }

        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
    }
}
