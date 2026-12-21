namespace SipatOnline.Learning.Application.Conversion;

/// <summary>What the conversion use cases report without stopping for it.</summary>
public interface IConversionLog
{
    /// <summary>The failure of a job was not written: another worker owns it now.</summary>
    void FailureNotRecorded(Guid videoId);

    /// <summary>The failure of a job could not be written at all.</summary>
    void FailureNotSaved(Guid videoId, Exception exception);

    /// <summary>The original could not be removed; never a reason to undo the result.</summary>
    void SourceKept(Guid videoId, Exception exception);

    /// <summary>A video without a file in the storage was not queued.</summary>
    void NotQueued(Guid videoId);
}
