namespace SipatOnline.Learning.Application.Reach;

/// <summary>Whether whoever asks reaches a person of the company; who is out of reach is as if they did not exist.</summary>
public interface IReachedPeople
{
    Task<bool> ReachesAsync(Guid tenantId, Guid participantId, CancellationToken token);
}
