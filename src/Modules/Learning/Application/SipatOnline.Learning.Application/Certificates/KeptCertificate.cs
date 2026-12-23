using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>A certificate already issued.</summary>
/// <param name="ArchiveKey">Where its PDF is in the archive; null when it is not saved yet.</param>
public sealed record KeptCertificate(ParticipationCertificate Certificate, string? ArchiveKey);
