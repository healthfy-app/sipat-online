using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>
/// The list of assuntos in memory, and the ones each video and each game is in. Every video asked about is there, and every
/// change goes to the journal.
/// </summary>
internal sealed class FakeSubjects(params VideoSubject[] listed) : ISubjectStore, IVideoSubjectStore, IGameSubjectStore
{
    /// <summary>The scene's, in the tests that read the order.</summary>
    public List<string>? Journal { get; init; }

    public List<VideoSubject> Listed { get; } = [.. listed];

    public HashSet<(Guid VideoId, Guid SubjectId)> OfVideos { get; } = [];

    public List<GameSubjects> OfGames { get; } = [];

    public Task<IReadOnlyList<VideoSubject>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<VideoSubject>>(Listed);

    public Task<VideoSubject?> HoldNamedAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult(Listed.FirstOrDefault(subject => string.Equals(subject.Name, name, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> AllExistAsync(IReadOnlyCollection<Guid> subjectIds, CancellationToken cancellationToken) =>
        Task.FromResult(subjectIds.All(id => Listed.Any(subject => subject.Id == id)));

    public Task AddAsync(VideoSubject subject, CancellationToken cancellationToken)
    {
        Journal?.Add("subject:add");
        Listed.Add(subject);
        return Task.CompletedTask;
    }

    public Task<VideoSubject?> DeleteAsync(Guid subjectId, CancellationToken cancellationToken)
    {
        Journal?.Add("subject:delete");
        var subject = Listed.Find(item => item.Id == subjectId);
        if (subject is not null) Listed.Remove(subject);
        return Task.FromResult(subject);
    }

    Task<IReadOnlyList<VideoSubjects>> IVideoSubjectStore.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<VideoSubjects>>(
            [.. OfVideos.GroupBy(row => row.VideoId, row => row.SubjectId).Select(video => new VideoSubjects(video.Key, [.. video]))]);

    public async Task<IReadOnlyList<VideoSubjects>> OfVideosAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
        [.. (await ((IVideoSubjectStore)this).ListAsync(cancellationToken)).Where(video => videoIds.Contains(video.VideoId))];

    public Task<IReadOnlyList<ChangedVideo>> ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
    {
        Journal?.Add("video:subjects");
        var changed = change.On(change.VideoIds, OfVideos.ToLookup(row => row.VideoId, row => row.SubjectId));
        OfVideos.ExceptWith(changed.SelectMany(video => video.Removed, (video, id) => (video.VideoId, id)));
        OfVideos.UnionWith(changed.SelectMany(video => video.Added, (video, id) => (video.VideoId, id)));
        return Task.FromResult(changed);
    }

    Task<IReadOnlyList<GameSubjects>> IGameSubjectStore.ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<GameSubjects>>(OfGames);

    public Task SetAsync(GameSubjects subjects, CancellationToken cancellationToken)
    {
        Journal?.Add("game:subjects");
        OfGames.Add(subjects);
        return Task.CompletedTask;
    }
}
