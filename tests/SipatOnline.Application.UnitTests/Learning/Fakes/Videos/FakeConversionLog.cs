using SipatOnline.Learning.Application.Conversion;
using SipatOnline.Learning.Domain.Conversion;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>What the conversion reported, in the order it was said.</summary>
internal sealed class FakeConversionLog : IConversionLog, IConversionRunLog
{
    public List<string> Lines { get; } = [];

    public void FailureNotRecorded(Guid videoId) => Lines.Add("failure not recorded");

    public void FailureNotSaved(Guid videoId, Exception exception) => Lines.Add("failure not saved");

    public void SourceKept(Guid videoId, Exception exception) => Lines.Add("source kept");

    public void NotQueued(Guid videoId) => Lines.Add("not queued");

    public void Converted(Guid videoId, RenditionPlan plan) => Lines.Add("converted");

    public void NotConverted(Guid videoId, string error) => Lines.Add("not converted");

    public void Broke(Guid videoId, Exception exception) => Lines.Add("broke");

    public void TakenOver(ClaimedConversionJob job) => Lines.Add("taken over");

    public void NotReturned(Guid videoId, Exception exception) => Lines.Add("not returned");
}
