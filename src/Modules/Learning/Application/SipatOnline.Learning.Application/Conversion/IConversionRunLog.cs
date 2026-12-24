using SipatOnline.Learning.Domain.Conversion;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>What a conversion reports as it goes.</summary>
public interface IConversionRunLog
{
    void Converted(Guid videoId, RenditionPlan plan);

    /// <summary>The video could not be converted, for the reason its job keeps.</summary>
    void NotConverted(Guid videoId, string error);

    /// <summary>The conversion broke in a way nobody expected.</summary>
    void Broke(Guid videoId, Exception exception);

    /// <summary>Another worker took the job over: this one stopped and recorded nothing.</summary>
    void TakenOver(ClaimedConversionJob job);

    /// <summary>The run cut short by a shutdown did not go back to the queue; it does once its lease expires.</summary>
    void NotReturned(Guid videoId, Exception exception);
}
