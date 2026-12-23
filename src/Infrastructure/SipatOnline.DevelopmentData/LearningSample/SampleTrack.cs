using SipatOnline.DevelopmentData.Videos;

namespace SipatOnline.DevelopmentData.LearningSample;

/// <summary>A track of the learning sample: one lesson, which plays one public video.</summary>
/// <param name="Seed">What is its own in the id it gets in each company.</param>
/// <param name="Video">The name of the sample it plays.</param>
public sealed record SampleTrack(Guid Seed, string Title, string Description, string LessonTitle, string LessonDescription, string Video)
{
    public DevelopmentTrack In(Guid companyId, Guid trainingId) => new(
        SampleTracks.IdIn(companyId, Seed), companyId, trainingId, Title, Description,
        [new DevelopmentLesson(LessonTitle, LessonDescription, PublicSampleVideos.Reference(Video))]);
}
