namespace SipatOnline.Learning.Application.Reports;

/// <summary>What a person made of the games of their trainings, and the certificates they have.</summary>
public sealed record ParticipantOutcomes(int CompletedActivities, int SkippedActivities, IReadOnlyList<OutcomeCertificate> Certificates);
