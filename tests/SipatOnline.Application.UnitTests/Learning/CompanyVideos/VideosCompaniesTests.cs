using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Application.UnitTests.Learning.CompanyVideos;

/// <summary>The companies the videos of the library are private to.</summary>
public sealed class VideosCompaniesTests
{
    private readonly Guid company = Guid.NewGuid();
    private readonly FakeVideoCompanies videos = new();

    [Fact]
    public async Task Many_videos_are_given_only_to_companies_there_are()
    {
        var scene = new CatalogScene();
        var change = new ChangeVideosCompanies(scene.Access, new FakeCompanyDirectory((company, "Empresa Cedro")), videos, scene.Changes);
        var asked = BulkVideoChange.Of([Guid.NewGuid()], [company], null);

        Assert.True((await change.HandleAsync(new ChangeVideosCompaniesCommand(asked), default)).IsSuccess);
        Assert.Same(asked, Assert.Single(videos.Changes));
        Assert.Equal(CompanyVideoErrors.CompanyNotListed,
            (await change.HandleAsync(new ChangeVideosCompaniesCommand(asked with { Add = [Guid.NewGuid()] }), default)).Error);
        Assert.Single(videos.Changes);
    }

    [Fact]
    public async Task Whose_each_is_is_for_the_operation_to_see_and_to_say()
    {
        var scene = new CatalogScene(company);
        var access = scene.Access;

        Assert.Equal(CatalogErrors.Forbidden, (await new ListVideoCompanies(access, videos).HandleAsync(new ListVideoCompaniesQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden,
            (await new ChangeVideosCompanies(access, new FakeCompanyDirectory(), videos, scene.Changes)
                .HandleAsync(new ChangeVideosCompaniesCommand(BulkVideoChange.Of(null, null, null)), default)).Error);
        Assert.Empty(videos.Changes);
    }

    private sealed class FakeVideoCompanies : IVideoCompanyStore
    {
        public List<BulkVideoChange> Changes { get; } = [];

        public Task<IReadOnlyList<VideoCompanies>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<VideoCompanies>>([]);

        public Task ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
        {
            Changes.Add(change);
            return Task.CompletedTask;
        }
    }
}
