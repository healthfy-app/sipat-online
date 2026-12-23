using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The dub of a video in one language as it is kept: who spoke it (null while there is no sound) and the voice asked for.</summary>
public sealed record DubRow(string Language, string Status, string? Error, string? Speaker, string? Voice);
