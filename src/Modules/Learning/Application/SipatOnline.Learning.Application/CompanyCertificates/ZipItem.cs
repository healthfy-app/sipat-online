using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>A file of a .zip, open to be read once.</summary>
/// <param name="Name">Its path inside the .zip.</param>
public sealed record ZipItem(string Name, Stream Content);
