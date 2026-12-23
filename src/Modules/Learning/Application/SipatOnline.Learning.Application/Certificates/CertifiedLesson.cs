namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What the certificate needs of a video.</summary>
public sealed record CertifiedLesson(Guid RevisionId, long DurationMilliseconds, string ProviderAssetReference, bool IsBonus);
