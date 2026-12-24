namespace SipatOnline.Learning.Application.Videos;

/// <summary>How long the signed links of the videos and the unfinished uploads last.</summary>
public sealed class VideoLinkOptions
{
    public const string SectionName = "SipatOnline:VideoLinks";

    /// <summary>The storage signs no link for longer than this.</summary>
    private static readonly TimeSpan LongestLink = TimeSpan.FromDays(7);

    /// <summary>The operator's preview of a video.</summary>
    public TimeSpan Preview { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>The video of a lesson asked for by its own address.</summary>
    public TimeSpan Lesson { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>The dubbed sound of a lesson: it plays beside the video, which may be paused for long.</summary>
    public TimeSpan LessonAudio { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Long enough to start a 2 GB upload late in a queue on a slow office uplink.</summary>
    public TimeSpan DirectUpload { get; set; } = TimeSpan.FromHours(3);

    /// <summary>A part link only has to last until its part goes out; after a pause the browser asks for new ones.</summary>
    public TimeSpan UploadPart { get; set; } = TimeSpan.FromHours(1);

    /// <summary>The bucket drops unfinished multipart uploads after a day (lifecycle rule on uploads/).</summary>
    public TimeSpan UnfinishedUpload { get; set; } = TimeSpan.FromDays(1);

    public bool IsValid =>
        UnfinishedUpload > TimeSpan.Zero &&
        new[] { Preview, Lesson, LessonAudio, DirectUpload, UploadPart }.All(link => link > TimeSpan.Zero && link <= LongestLink);
}
