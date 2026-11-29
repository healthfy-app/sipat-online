namespace SipatOnline.Infrastructure.Learning;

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
}
