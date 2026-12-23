using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>What a conversion reports as it goes.</summary>
public interface IConversionRunLog
{
    void Converted(Guid videoId, RenditionPlan plan);

    /// <summary>The video could not be converted, for the reason its record keeps.</summary>
    void NotConverted(Guid videoId, string error);

    /// <summary>The conversion broke in a way nobody expected.</summary>
    void Broke(Guid videoId, Exception exception);

    /// <summary>Another worker took the job over: this one stopped and recorded nothing.</summary>
    void TakenOver(ClaimedConversionJob job);

    /// <summary>The run cut short by a shutdown did not go back to the queue; it does once its lease expires.</summary>
    void NotReturned(Guid videoId, Exception exception);
}
