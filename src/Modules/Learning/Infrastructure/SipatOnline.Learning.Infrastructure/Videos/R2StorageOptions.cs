using Microsoft.Extensions.Configuration;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>Section "SipatOnline:VideoStorage:R2". ServiceUrl in production: https://ACCOUNT_ID.r2.cloudflarestorage.com</summary>
public sealed class R2StorageOptions
{
    public const string SectionName = "SipatOnline:VideoStorage:R2";

    public string ServiceUrl { get; set; } = string.Empty;
    public string AccessKeyId { get; set; } = string.Empty;
    public string SecretAccessKey { get; set; } = string.Empty;
    public string Bucket { get; set; } = string.Empty;

    /// <summary>The operator's browser PUTs originals straight to the bucket; needs a CORS rule on it for the web origin.</summary>
    public bool DirectUpload { get; set; }

    /// <summary>
    /// Own domain the participant watches from (for example https://videos.sipatonline.com.br), served by the Worker
    /// straight from the bucket. Empty keeps the S3 presigned links, which only work on r2.cloudflarestorage.com.
    /// </summary>
    public string PublicBaseUrl { get; set; } = string.Empty;

    /// <summary>Secret shared with the Worker that signs the PublicBaseUrl links (at least 32 characters).</summary>
    public string UrlSigningKey { get; set; } = string.Empty;

    /// <summary>
    /// Folder where this machine keeps a copy of the bucket's videos, with the bucket's own layout
    /// (<c>videos/&lt;id&gt;/720p.mp4</c>), filled by deploy/scripts/copy-videos.sh. A file found there is handed over from
    /// the disk when the API serves a video itself: no trip to R2, and it still works with R2 out. Empty: no copy.
    /// </summary>
    public string LocalCopyPath { get; set; } = string.Empty;

    /// <summary>
    /// True: each version the API stores in the bucket is also put in <see cref="LocalCopyPath"/> right then (the
    /// converted file is on this machine at that moment), so a new video is in the copy without waiting for the
    /// nightly run of copy-videos.sh. False: the API only reads the copy.
    /// </summary>
    public bool KeepLocalCopy { get; set; }

    /// <summary>The free space the disk must keep after a file is put in the copy; with less, the file is not copied.</summary>
    public long LocalCopyMinFreeBytes { get; set; } = 10L * 1024 * 1024 * 1024;

    /// <summary>True for the plain-HTTP MinIO of the tests; R2 itself is always HTTPS.</summary>
    public bool UsesHttp => ServiceUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    /// <summary>What is configured, or a refusal to start that names what is missing (never what it holds).</summary>
    public static R2StorageOptions From(IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);
        var options = section.Get<R2StorageOptions>() ?? new R2StorageOptions();
        Require(options.ServiceUrl, nameof(ServiceUrl));
        Require(options.AccessKeyId, nameof(AccessKeyId));
        Require(options.SecretAccessKey, nameof(SecretAccessKey));
        Require(options.Bucket, nameof(Bucket));
        options.PublicBaseUrl = options.PublicBaseUrl.Trim().TrimEnd('/');
        options.RequireSignedAddress();
        options.LocalCopyPath = options.LocalCopyPath.Trim();
        if (section.GetValue<int?>("LocalCopyMinFreeGb") is { } gigabytes and >= 0) options.LocalCopyMinFreeBytes = gigabytes * 1024L * 1024 * 1024;
        return options;
    }

    /// <summary>The own domain of the videos, when there is one, is only an https address, and the key that signs its links is long enough.</summary>
    private void RequireSignedAddress()
    {
        if (PublicBaseUrl.Length == 0) return;
        if (!Uri.TryCreate(PublicBaseUrl, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps || address.AbsolutePath != "/")
            throw new InvalidOperationException($"{SectionName}:{nameof(PublicBaseUrl)} deve ser só o endereço https do domínio de vídeos.");
        if (UrlSigningKey.Length < SignedVideoUrl.MinimumKeyLength)
            throw new InvalidOperationException($"Configure {SectionName}:{nameof(UrlSigningKey)} com pelo menos {SignedVideoUrl.MinimumKeyLength} caracteres.");
    }

    private static void Require(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new InvalidOperationException($"Configure {SectionName}:{field}.");
    }
}
