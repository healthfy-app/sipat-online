using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>Everyone has a picture and a character, told only to who asks for them.</summary>
internal sealed class FakeRankingFaces : IRankingFaces
{
    public IReadOnlyCollection<Guid> PicturesOf { get; private set; } = [];

    public IReadOnlyCollection<Guid> AvatarsOf { get; private set; } = [];

    public Task<IReadOnlyDictionary<Guid, string>> PicturesAsync(Guid companyId, IReadOnlyCollection<Guid> people, CancellationToken cancellationToken)
    {
        PicturesOf = people;
        return Task.FromResult<IReadOnlyDictionary<Guid, string>>(people.ToDictionary(id => id, Picture));
    }

    public Task<IReadOnlyDictionary<Guid, string>> AvatarsAsync(Guid companyId, IReadOnlyCollection<Guid> people, CancellationToken cancellationToken)
    {
        AvatarsOf = people;
        return Task.FromResult<IReadOnlyDictionary<Guid, string>>(people.ToDictionary(id => id, Avatar));
    }

    public static string Picture(Guid person) => $"foto de {person:N}";

    public static string Avatar(Guid person) => $"personagem de {person:N}";
}
