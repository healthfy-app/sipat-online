namespace SipatOnline.Tenancy.Application.Partners.Trainings;

/// <summary>A published training of one of the partner's companies: who received it, and who finished it (has the certificate).</summary>
public sealed record PartnerTrainingLine(Guid CompanyId, string CompanyName, string? LogoReference, Guid TrainingId, string Title,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Received, int Finished);
