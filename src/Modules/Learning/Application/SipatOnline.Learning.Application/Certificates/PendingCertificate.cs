namespace SipatOnline.Learning.Application.Certificates;

/// <summary>Someone who watched every video of a training and has no certificate of it yet.</summary>
/// <param name="CompletedAt">When they finished the last of those videos: the date printed on the certificate.</param>
public sealed record PendingCertificate(Guid TenantId, Guid ParticipantId, Guid SipatEventId, DateTimeOffset CompletedAt);
