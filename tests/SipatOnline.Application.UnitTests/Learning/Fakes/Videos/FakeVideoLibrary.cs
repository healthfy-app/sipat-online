using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Trainings;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>The library in memory; every change goes to the journal.</summary>
internal sealed class FakeVideoLibrary(List<string> journal, params PlatformCourseVideo[] kept) : IVideoLibraryReads, IVideoLibraryStore
{
    public Dictionary<Guid, PlatformCourseVideo> Videos { get; } = kept.ToDictionary(video => video.Id);

    /// <summary>Where every video is used.</summary>
    public VideoUsage Usage { get; init; } = new(0, 0);

    /// <summary>The trainings every video is in.</summary>
    public IReadOnlyList<TrainingWithVideo> Trainings { get; init; } = [];

    /// <summary>Someone who registers the same link between the look and the save.</summary>
    public PlatformCourseVideo? RegisteredMeanwhile { get; init; }

    /// <summary>The save that fails, to see what is left behind.</summary>
    public bool FailsToAdd { get; init; }

    public DateTimeOffset? AskedUploadingSince { get; private set; }

    public Task<PlatformCourseVideo?> FindAsync(Guid videoId, CancellationToken cancellationToken) =>
        Task.FromResult(Videos.GetValueOrDefault(videoId));

    public Task<IReadOnlyList<PlatformCourseVideo>> FindManyAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlatformCourseVideo>>(videoIds.Where(Videos.ContainsKey).Select(id => Videos[id]).ToArray());

    public Task<PlatformCourseVideo?> FindExternalAsync(VideoProvider provider, string externalId, CancellationToken cancellationToken) =>
        Task.FromResult(Videos.Values.SingleOrDefault(video => video.Provider == provider && video.ExternalId == externalId));

    public Task<IReadOnlyList<PlatformLibraryVideo>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlatformLibraryVideo>>(
            Videos.Values.Where(video => video.Status != PlatformVideoStatus.Uploading).Select(video => new PlatformLibraryVideo(video, 2)).ToArray());

    public Task<IReadOnlyList<PlatformCourseVideo>> ListUploadingAsync(DateTimeOffset since, CancellationToken cancellationToken)
    {
        AskedUploadingSince = since;
        return Task.FromResult<IReadOnlyList<PlatformCourseVideo>>(
            Videos.Values.Where(video => video.Status == PlatformVideoStatus.Uploading).ToArray());
    }

    public Task<Page<TrainingWithVideo>> TrainingsAsync(Guid videoId, ListAsked list, CancellationToken cancellationToken) =>
        Task.FromResult(list.Page.Cut(Trainings, training => training));

    public Task<VideoUsage> UsageAsync(Guid videoId, CancellationToken cancellationToken) => Task.FromResult(Usage);

    public Task AddAsync(PlatformCourseVideo video, CancellationToken cancellationToken)
    {
        if (FailsToAdd) throw new InvalidOperationException("The library is out.");
        Videos[video.Id] = video;
        journal.Add("library:add");
        return Task.CompletedTask;
    }

    public Task<PlatformCourseVideo> AddExternalAsync(PlatformCourseVideo video, CancellationToken cancellationToken)
    {
        if (RegisteredMeanwhile is { } theirs) return Task.FromResult(theirs);
        Videos[video.Id] = video;
        journal.Add("library:add");
        return Task.FromResult(video);
    }

    public Task<bool> RenameAsync(Guid videoId, string title, CancellationToken cancellationToken)
    {
        journal.Add("library:rename");
        if (!Videos.TryGetValue(videoId, out var video)) return Task.FromResult(false);
        Videos[videoId] = video with { Title = title };
        return Task.FromResult(true);
    }

    public Task<bool> HoldAsync(Guid videoId, CancellationToken cancellationToken)
    {
        journal.Add("library:hold");
        return Task.FromResult(Videos.ContainsKey(videoId));
    }

    public Task<bool> DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        journal.Add("library:delete");
        return Task.FromResult(Videos.Remove(videoId));
    }

    public Task<bool> DeleteUploadingAsync(Guid videoId, CancellationToken cancellationToken)
    {
        journal.Add("library:delete-uploading");
        return Task.FromResult(Videos.GetValueOrDefault(videoId) is { Status: PlatformVideoStatus.Uploading } && Videos.Remove(videoId));
    }
}
