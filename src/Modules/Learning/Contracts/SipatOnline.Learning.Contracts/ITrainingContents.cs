namespace SipatOnline.Learning.Contracts;

/// <summary>
/// The content every training is born with: where its days (Títulos), videos and cover live. What changes here goes in the
/// save of who asks, with the training itself.
/// </summary>
public interface ITrainingContents
{
    /// <summary>Opens the empty content of a training of the company, and gives its id for the training to keep.</summary>
    Guid Open(Guid companyId, string title, DateTimeOffset createdAt);

    /// <summary>One name: the content carries the training's.</summary>
    Task RenameAsync(Guid contentId, string title, CancellationToken cancellationToken);
}
