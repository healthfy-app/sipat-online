using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Publishes a training not published yet, with its audit line. Other published trainings of the company stay as they are.</summary>
public sealed class ProgramPublishing(IProgramTrainings trainings, DayBoard board, ProgramAudit audit)
{
    /// <summary>Why it did not go out, or null.</summary>
    public async Task<DomainError?> PublishAsync(ProgramTraining training, CancellationToken cancellationToken)
    {
        if (training.Published) return null;
        if (await trainings.PublishAsync(training.Id, cancellationToken) is { } refused) return refused;
        // the audit line first, so the one save keeps the change and its line together
        await audit.WriteAsync(new TenantId(training.TenantId), "sipat.published", "sipat_event", training.Id, cancellationToken);
        await board.SaveAsync(cancellationToken);
        return null;
    }
}
