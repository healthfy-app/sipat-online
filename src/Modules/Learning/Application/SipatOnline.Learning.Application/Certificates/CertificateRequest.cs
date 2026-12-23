namespace SipatOnline.Learning.Application.Certificates;

/// <summary>A certificate asked for, by the person or by the worker.</summary>
/// <param name="IssuedAt">The date printed on it.</param>
public sealed record CertificateRequest(Guid TenantId, Guid ParticipantId, Guid SipatEventId, DateTimeOffset IssuedAt);
