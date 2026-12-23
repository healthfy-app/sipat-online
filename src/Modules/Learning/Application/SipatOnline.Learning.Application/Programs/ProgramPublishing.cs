using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Publishes a training not published yet, with its audit line. Other published trainings of the company stay as they are.</summary>
public sealed class ProgramPublishing(IProgramTrainings trainings, ProgramChange change)
{
    /// <summary>Why it did not go out, or null.</summary>
    public async Task<DomainError?> PublishAsync(ProgramTraining training, CancellationToken cancellationToken)
    {
        if (training.Published) return null;
        var published = await change.RunAsync(
            async token => await trainings.PublishAsync(training.Id, token) is { } refused ? refused : Done.Success,
            ProgramAct.OnTraining("sipat.published", training), cancellationToken);
        return published.IsSuccess ? null : published.Error;
    }
}
