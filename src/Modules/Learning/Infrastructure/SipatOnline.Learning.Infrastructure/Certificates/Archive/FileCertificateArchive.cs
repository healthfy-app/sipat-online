using SipatOnline.Learning.Application.Certificates.Archive;

namespace SipatOnline.Learning.Infrastructure.Certificates.Archive;

/// <summary>The certificates in a folder, the same tree as in R2 (local Docker keeps them in the volume of the videos).</summary>
public sealed class FileCertificateArchive(string? root) : ICertificateArchive
{
    private readonly string? folder = string.IsNullOrWhiteSpace(root) ? null : Path.GetFullPath(root);

    public bool IsAvailable => folder is not null;

    public async Task SaveAsync(string key, byte[] document, CancellationToken token)
    {
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // written beside and then put in place, so a download never reads half a file
        var partial = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllBytesAsync(partial, document, token);
            File.Move(partial, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(partial)) File.Delete(partial);
        }
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken token)
    {
        var path = PathOf(key);
        return Task.FromResult<Stream?>(File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81_920, FileOptions.Asynchronous)
            : null);
    }

    public Task<bool> MoveAsync(string from, string to, CancellationToken token)
    {
        var source = PathOf(from);
        if (!File.Exists(source)) return Task.FromResult(false);
        var target = PathOf(to);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Move(source, target, overwrite: true);
        return Task.FromResult(true);
    }

    private string PathOf(string key)
    {
        var baseFolder = folder ?? throw new InvalidOperationException("No folder is configured for the certificates.");
        var path = Path.GetFullPath(Path.Combine(baseFolder, key.Replace('/', Path.DirectorySeparatorChar)));
        return path.StartsWith(baseFolder + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? path
            : throw new InvalidOperationException("The certificate key leaves the folder of the certificates.");
    }
}
