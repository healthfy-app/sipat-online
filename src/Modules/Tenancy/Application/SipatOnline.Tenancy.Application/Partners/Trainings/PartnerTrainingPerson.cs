namespace SipatOnline.Tenancy.Application.Partners.Trainings;

/// <summary>Someone who received a training of a partner's company, and when they finished it, if they did. Without a name, the account is gone.</summary>
public sealed record PartnerTrainingPerson(Guid PersonId, string? Person, string? Login, string? Unit, DateTimeOffset? FinishedAt);
