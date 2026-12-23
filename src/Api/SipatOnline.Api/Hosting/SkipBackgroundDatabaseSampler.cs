using System.Diagnostics;
using OpenTelemetry.Trace;

namespace SipatOnline.Api.Hosting;

/// <summary>
/// Drops the database spans that start a trace on their own: the polling of the video conversion
/// queue every 30 s and the start-up queries. The SQL of a request (a child span) is always kept.
/// </summary>
internal sealed class SkipBackgroundDatabaseSampler : Sampler
{
    private static readonly SamplingResult Drop = new(SamplingDecision.Drop);
    private static readonly SamplingResult Keep = new(SamplingDecision.RecordAndSample);

    public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
    {
        if (samplingParameters.ParentContext.TraceId != default)
        {
            return samplingParameters.ParentContext.TraceFlags.HasFlag(ActivityTraceFlags.Recorded) ? Keep : Drop;
        }

        var isDatabase = samplingParameters.Kind == ActivityKind.Client &&
            (samplingParameters.Name == "postgresql" ||
             samplingParameters.Name.StartsWith("CONNECT ", StringComparison.Ordinal) ||
             samplingParameters.Tags?.Any(tag => tag.Key is "db.system" or "db.system.name") is true);
        return isDatabase ? Drop : Keep;
    }
}
