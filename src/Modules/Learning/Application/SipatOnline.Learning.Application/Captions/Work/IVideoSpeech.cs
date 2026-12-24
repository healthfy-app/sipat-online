namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>Who listens to the videos and writes down what is said.</summary>
public interface IVideoSpeech
{
    /// <summary>What is said in a video, from its stored file. The work files go away after.</summary>
    Task<HeardSpeech> ListenAsync(Guid videoId, CancellationToken cancellationToken);
}
