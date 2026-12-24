using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs.Launching;

/// <summary>Delivers the days of a training to its participants, in the transaction of who calls.</summary>
public interface IProgramDelivery
{
    /// <param name="training">The training, held by the caller.</param>
    Task<Result<ProgramApplication>> DeliverAsync(ProgramTraining training, IReadOnlyList<ProgramDay> days, CancellationToken cancellationToken);
}
