namespace SipatOnline.Learning.Application.Ranking;

/// <summary>The faces of the people listed in a ranking. Read at each answer: a picture taken down is out of it at once.</summary>
public interface IRankingFaces
{
    /// <summary>The address of the picture of each of these people who has one.</summary>
    Task<IReadOnlyDictionary<Guid, string>> PicturesAsync(Guid companyId, IReadOnlyCollection<Guid> people, CancellationToken cancellationToken);

    /// <summary>The character each of these people chose, for who chose one.</summary>
    Task<IReadOnlyDictionary<Guid, string>> AvatarsAsync(Guid companyId, IReadOnlyCollection<Guid> people, CancellationToken cancellationToken);
}
