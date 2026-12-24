namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>The folders of the work path: the upload waiting for its conversion, the outputs of one run, and a dub being made.</summary>
public static class ConversionWorkspace
{
    /// <summary>The absolute folder that holds the uploaded source of one video until its conversion succeeds or fails.</summary>
    public static string WorkFolder(VideoConversionOptions options, Guid videoId) =>
        Path.Combine(Path.GetFullPath(options.WorkPath), videoId.ToString("N"));

    /// <summary>The scratch folder of one conversion run (its outputs), <c>WorkPath/jobs/{jobId:N}/</c>; deleted when the run ends.</summary>
    public static string JobFolder(VideoConversionOptions options, Guid jobId) =>
        Path.Combine(Path.GetFullPath(options.WorkPath), "jobs", jobId.ToString("N"));

    /// <summary>Where the dubs are made, <c>WorkPath/dubs/</c> (the system's temporary folder without a work path).</summary>
    public static string DubsFolder(VideoConversionOptions options) =>
        Path.Combine(string.IsNullOrWhiteSpace(options.WorkPath) ? Path.GetTempPath() : options.WorkPath, "dubs");

    /// <summary>The folder of the dub of one video, <c>WorkPath/dubs/{videoId:N}/</c>.</summary>
    public static string DubFolder(VideoConversionOptions options, Guid videoId) => Path.Combine(DubsFolder(options), videoId.ToString("N"));

    /// <summary>The scratch folder of the subtitles of one video, <c>WorkPath/captions/{videoId:N}/</c> (the system's temporary folder without a work path).</summary>
    public static string CaptionFolder(VideoConversionOptions options, Guid videoId) =>
        Path.Combine(string.IsNullOrWhiteSpace(options.WorkPath) ? Path.GetTempPath() : options.WorkPath, "captions", videoId.ToString("N"));

    /// <summary>With the file storage the source is kept by its own rules, as <c>{videoId:N}.video</c> in the work folder.</summary>
    public static FilePlatformCourseVideoStorage SourceStorage(VideoConversionOptions options, Guid videoId) =>
        new(WorkFolder(options, videoId), isDevelopment: false);

    /// <summary>Where <see cref="SourceStorage"/> keeps the upload (its 720p slot).</summary>
    public static string SourcePath(VideoConversionOptions options, Guid videoId) =>
        Path.Combine(WorkFolder(options, videoId), $"{videoId:N}.video");

    public static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Deletes a folder nothing depends on. What it answers is why it stayed: a file still held by a process that is ending,
    /// never a reason to undo the work.
    /// </summary>
    public static Exception? TryDeleteFolder(string folder)
    {
        try
        {
            DeleteFolder(folder);
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return exception;
        }
    }
}
