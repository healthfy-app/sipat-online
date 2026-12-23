namespace SipatOnline.Learning.Application.CompanyCertificates;

/// <summary>Puts files together in one .zip.</summary>
public interface IZipWriter
{
    /// <summary>
    /// The .zip, ready to be read from the start. Each file is taken, copied and closed before the next one; it is made on
    /// disk and leaves with its reader, so thousands of files never sit in memory.
    /// </summary>
    Task<Stream> WriteAsync(IAsyncEnumerable<ZipItem> items, CancellationToken token);
}
