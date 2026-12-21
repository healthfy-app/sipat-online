using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>Publishes a training not published yet, with its audit line. Other published trainings of the company stay as they are.</summary>
public sealed class ProgramPublishing(IProgramTrainings trainings, IProgramDays programDays, ProgramAudit audit)
{
    public async Task PublishAsync(ProgramTraining training, CancellationToken cancellationToken)
    {
        if (training.Published) return;
        trainings.Publish(training.Id);
        // the audit line first, so the one save keeps the change and its line together
        await audit.WriteAsync(new TenantId(training.TenantId), "sipat.published", "sipat_event", training.Id, cancellationToken);
        await programDays.SaveAsync(cancellationToken);
    }
}
