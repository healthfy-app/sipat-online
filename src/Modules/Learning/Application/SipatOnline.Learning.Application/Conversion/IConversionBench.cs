namespace SipatOnline.Learning.Application.Conversion;

/// <summary>Where videos are converted: the tools, and a work folder of its own for each job.</summary>
public interface IConversionBench
{
    /// <summary>A place for one job. What is made there goes away when it is left.</summary>
    IConversionWork Open(ClaimedConversionJob job);
}
