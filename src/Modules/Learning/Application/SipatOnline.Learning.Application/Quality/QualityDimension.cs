using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>What the sessions of a training are split by.</summary>
public enum QualityDimension
{
    Connection,
    Device,
    Quality,
    Day,

    /// <summary>Straight from the storage, or through the API (a network that does not reach the storage).</summary>
    Delivery
}
