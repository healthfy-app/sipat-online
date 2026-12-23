namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What is known of a participant and of the trainings given to them, for their certificates.</summary>
public interface ICertificateFacts
{
    /// <summary>Everything at once, in a fixed number of queries however many contents a training has.</summary>
    Task<CertificateFacts> OfAsync(Guid tenantId, Guid participantId, CancellationToken token);
}
