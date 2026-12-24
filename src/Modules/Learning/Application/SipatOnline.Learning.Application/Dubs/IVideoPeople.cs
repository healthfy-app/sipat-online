namespace SipatOnline.Learning.Application.Dubs;

/// <summary>Who hears a video and tells the people in it apart.</summary>
public interface IVideoPeople
{
    /// <summary>
    /// Who speaks when, from end to end of the video: one person, at least. It throws <see cref="WorkFailedException"/> when
    /// they could not be told apart.
    /// </summary>
    Task<HeardPeople> ListenAsync(Guid videoId, CancellationToken cancellationToken);
}
