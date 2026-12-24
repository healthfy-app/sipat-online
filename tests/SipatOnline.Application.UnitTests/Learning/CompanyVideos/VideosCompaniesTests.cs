using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>The companies the videos of the library are private to.</summary>
public sealed class VideosCompaniesTests
{
    private readonly Guid cedar = Guid.NewGuid();
    private readonly Guid pine = Guid.NewGuid();
    private readonly FakeVideoCompanies videos = new();

    [Fact]
    public async Task Each_video_that_changed_says_in_the_history_who_gained_it_and_who_lost_it()
    {
        var scene = new CatalogScene();
        var (one, other, same) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        videos.Kept.UnionWith([(one, pine), (same, cedar)]);

        Assert.True((await Change(scene).HandleAsync(new ChangeVideosCompaniesCommand([one, other, same], [cedar], [pine]), default)).IsSuccess);

        Assert.Equal([(same, cedar), (one, cedar), (other, cedar)], videos.Kept.OrderBy(row => row.VideoId == same ? 0 : row.VideoId == one ? 1 : 2));
        Assert.Equal(
            [("learning.platform_course.video_companies_changed", one.ToString(), $"+{cedar} -{pine}"),
             ("learning.platform_course.video_companies_changed", other.ToString(), $"+{cedar}")],
            scene.Audit.Records.Select(line => (line.Action, line.SubjectId, line.Detail!)));
    }

    [Fact]
    public async Task Videos_are_given_only_to_companies_there_are_and_a_thousand_at_a_time()
    {
        var change = Change(new CatalogScene());

        Assert.Equal(CompanyVideoErrors.CompanyNotListed,
            (await change.HandleAsync(new ChangeVideosCompaniesCommand([Guid.NewGuid()], [Guid.NewGuid()], null), default)).Error);
        Assert.Equal(VideoErrors.TooManyAtOnce,
            (await change.HandleAsync(new ChangeVideosCompaniesCommand([.. Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid())], [cedar], null), default)).Error);
        Assert.Empty(videos.Kept);
    }

    [Fact]
    public async Task Whose_each_is_is_for_the_operation_to_see_and_to_say()
    {
        var scene = new CatalogScene(cedar);

        Assert.Equal(CatalogErrors.Forbidden, (await new ListVideoCompanies(scene.Access, videos).HandleAsync(new ListVideoCompaniesQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden,
            (await Change(scene).HandleAsync(new ChangeVideosCompaniesCommand([Guid.NewGuid()], [cedar], null), default)).Error);
        Assert.Empty(videos.Kept);
    }

    [Fact]
    public void A_line_with_more_companies_than_the_history_holds_says_only_how_many()
    {
        Guid[] many = [.. Enumerable.Range(0, 40).Select(_ => Guid.NewGuid())];

        Assert.Equal("+40 -1", new ChangedVideo(Guid.NewGuid(), many, [cedar]).Told());
    }

    private ChangeVideosCompanies Change(CatalogScene scene) =>
        new(scene.Access, new FakeCompanyDirectory((cedar, "Empresa Cedro"), (pine, "Empresa Pinho")), videos, scene.Changes);

    /// <summary>Which video is private to which company. Every video asked about is there.</summary>
    private sealed class FakeVideoCompanies : IVideoCompanyStore
    {
        public HashSet<(Guid VideoId, Guid CompanyId)> Kept { get; } = [];

        public Task<IReadOnlyList<VideoCompanies>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<VideoCompanies>>([]);

        public Task<IReadOnlyList<ChangedVideo>> ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
        {
            var changed = change.On(change.VideoIds, Kept.ToLookup(row => row.VideoId, row => row.CompanyId));
            Kept.ExceptWith(changed.SelectMany(video => video.Removed, (video, id) => (video.VideoId, id)));
            Kept.UnionWith(changed.SelectMany(video => video.Added, (video, id) => (video.VideoId, id)));
            return Task.FromResult(changed);
        }
    }
}
