namespace SipatOnline.Learning.Application.Conversion;

/// <summary>The originals the conversion is done with.</summary>
public sealed class ConversionSources(IVideoSourceStore sourceStore, IConversionLog log)
{
    /// <summary>The original is no longer needed; failing to remove it is reported, never a reason to undo the result.</summary>
    public async Task DiscardAsync(Guid videoId)
    {
        try
        {
            await sourceStore.DeleteAsync(videoId, CancellationToken.None);
        }
        catch (Exception exception)
        {
            log.SourceKept(videoId, exception);
        }
    }
}
