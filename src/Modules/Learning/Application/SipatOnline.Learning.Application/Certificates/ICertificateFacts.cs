using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What is known of a participant and of the trainings given to them, for their certificates.</summary>
public interface ICertificateFacts
{
    /// <summary>Everything at once, in a fixed number of queries however many contents a training has.</summary>
    Task<CertificateFacts> OfAsync(Guid tenantId, Guid participantId, CancellationToken token);
}
