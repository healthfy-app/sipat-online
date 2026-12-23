namespace SipatOnline.Engagement.Contracts;

/// <summary>What a person said and liked in the chat, under the videos and in the help, for the copy of their own data.</summary>
public interface IPersonWritings
{
    Task<PersonWritings> OfAsync(Guid personId, CancellationToken cancellationToken);
}
