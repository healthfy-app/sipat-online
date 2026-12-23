using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The list of assuntos in memory, and the ones each video and each game is in.</summary>
internal sealed class FakeSubjects(params VideoSubject[] listed) : ISubjectStore, IVideoSubjectStore, IGameSubjectStore
{
    public List<VideoSubject> Listed { get; } = [.. listed];

    public List<VideoSubjects> OfVideos { get; } = [];

    public List<GameSubjects> OfGames { get; } = [];

    /// <summary>The last change to many videos.</summary>
    public BulkVideoChange? Changed { get; private set; }

    public Task<IReadOnlyList<VideoSubject>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<VideoSubject>>(Listed);

    public Task<VideoSubject?> FindNamedAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult(Listed.FirstOrDefault(subject => string.Equals(subject.Name, name, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> AllExistAsync(IReadOnlyCollection<Guid> subjectIds, CancellationToken cancellationToken) =>
        Task.FromResult(subjectIds.All(id => Listed.Any(subject => subject.Id == id)));

    public Task AddAsync(VideoSubject subject, CancellationToken cancellationToken)
    {
        Listed.Add(subject);
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid subjectId, CancellationToken cancellationToken) =>
        Task.FromResult(Listed.RemoveAll(subject => subject.Id == subjectId) > 0);

    Task<IReadOnlyList<VideoSubjects>> IVideoSubjectStore.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VideoSubjects>>(OfVideos);

    public Task SetAsync(VideoSubjects subjects, CancellationToken cancellationToken)
    {
        OfVideos.Add(subjects);
        return Task.CompletedTask;
    }

    public Task ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
    {
        Changed = change;
        return Task.CompletedTask;
    }

    Task<IReadOnlyList<GameSubjects>> IGameSubjectStore.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GameSubjects>>(OfGames);

    public Task SetAsync(GameSubjects subjects, CancellationToken cancellationToken)
    {
        OfGames.Add(subjects);
        return Task.CompletedTask;
    }
}
