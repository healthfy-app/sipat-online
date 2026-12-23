namespace SipatOnline.Learning.Application;

/// <summary>
/// Work done in the background (subtitles, a translation, a dub) that could not be finished for a reason whoever asked for
/// it can read. Its message is shown on the panel as it is; the technical cause goes in the inner exception, to the log.
/// </summary>
public sealed class WorkFailedException(string message, Exception? cause = null) : Exception(message, cause)
{
    /// <summary>What the panel says about a failure: the reason, when it was written for people; otherwise <paramref name="plain"/>.</summary>
    public static string Told(Exception failure, string plain) => failure is WorkFailedException ? failure.Message : plain;
}
