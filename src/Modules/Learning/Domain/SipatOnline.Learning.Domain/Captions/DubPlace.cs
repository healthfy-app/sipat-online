using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Domain.Captions;

/// <summary>Where a spoken sentence goes in the dub: when it starts, in seconds, and how much faster it is played to fit.</summary>
public sealed record DubPlace(double Start, double Tempo);
