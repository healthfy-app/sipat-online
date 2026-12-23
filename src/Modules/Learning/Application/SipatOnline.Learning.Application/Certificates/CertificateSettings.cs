using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>How this installation issues certificates.</summary>
/// <param name="IsDemonstration">It is one to try the product on: every certificate says it is a demonstration.</param>
public sealed record CertificateSettings(bool IsDemonstration);
