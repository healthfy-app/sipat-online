using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>The list of assuntos in memory, and the ones each video and each game is in. Every video asked about is there.</summary>
internal sealed class FakeSubjects(params VideoSubject[] listed) : ISubjectStore, IVideoSubjectStore, IGameSubjectStore
{
    public List<VideoSubject> Listed { get; } = [.. listed];

    public HashSet<(Guid VideoId, Guid SubjectId)> OfVideos { get; } = [];

    public List<GameSubjects> OfGames { get; } = [];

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

    public Task<VideoSubject?> DeleteAsync(Guid subjectId, CancellationToken cancellationToken)
    {
        var subject = Listed.Find(item => item.Id == subjectId);
        if (subject is not null) Listed.Remove(subject);
        return Task.FromResult(subject);
    }

    Task<IReadOnlyList<VideoSubjects>> IVideoSubjectStore.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VideoSubjects>>(
            [.. OfVideos.GroupBy(row => row.VideoId, row => row.SubjectId).Select(video => new VideoSubjects(video.Key, [.. video]))]);

    public Task<IReadOnlyList<ChangedVideo>> ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
    {
        var changed = change.On(change.VideoIds, OfVideos.ToLookup(row => row.VideoId, row => row.SubjectId));
        OfVideos.ExceptWith(changed.SelectMany(video => video.Removed, (video, id) => (video.VideoId, id)));
        OfVideos.UnionWith(changed.SelectMany(video => video.Added, (video, id) => (video.VideoId, id)));
        return Task.FromResult(changed);
    }

    Task<IReadOnlyList<GameSubjects>> IGameSubjectStore.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GameSubjects>>(OfGames);

    public Task SetAsync(GameSubjects subjects, CancellationToken cancellationToken)
    {
        OfGames.Add(subjects);
        return Task.CompletedTask;
    }
}
