using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What the certificate says of a training.</summary>
/// <param name="IsPublished">It is out: a draft or a cancelled one gives no certificate.</param>
public sealed record CertifiedTraining(Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool IsPublished);
