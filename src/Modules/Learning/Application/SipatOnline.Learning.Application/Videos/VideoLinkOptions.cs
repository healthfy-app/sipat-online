namespace SipatOnline.Learning.Application.Catalog;

/// <summary>How long the catalog's signed links and unfinished uploads last.</summary>
public static class CatalogLinkLifetimes
{
    /// <summary>The operator's preview of a video.</summary>
    public static readonly TimeSpan Preview = TimeSpan.FromMinutes(10);

    /// <summary>The video of a lesson asked for by its own address.</summary>
    public static readonly TimeSpan Lesson = TimeSpan.FromMinutes(10);

    /// <summary>The dubbed sound of a lesson: it plays beside the video, which may be paused for long.</summary>
    public static readonly TimeSpan LessonAudio = TimeSpan.FromMinutes(30);

    /// <summary>Long enough to start a 2 GB upload late in a queue on a slow office uplink.</summary>
    public static readonly TimeSpan DirectUpload = TimeSpan.FromHours(3);

    /// <summary>A part link only has to last until its part goes out; after a pause the browser asks for new ones.</summary>
    public static readonly TimeSpan UploadPart = TimeSpan.FromHours(1);

    /// <summary>The bucket drops unfinished multipart uploads after a day (lifecycle rule on uploads/).</summary>
    public static readonly TimeSpan UnfinishedUpload = TimeSpan.FromDays(1);
}
