using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Pictures;
using SipatOnline.Learning.Application.Videos.Trainings;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Videos;

/// <summary>What the operation does with a video that is already in the library.</summary>
public sealed class LibraryVideoTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1];

    [Fact]
    public async Task The_library_shows_first_what_is_being_sent_and_only_since_the_bucket_keeps_it()
    {
        var scene = new VideoScene();
        var ready = scene.Keep(VideoScene.Video());
        var sending = scene.Keep(VideoScene.Video(PlatformVideoStatus.Uploading));

        var listed = await new ListLibraryVideos(scene.Access, scene.Library, scene.Links).HandleAsync(new ListLibraryVideosQuery(), default);

        Assert.Equal([(sending.Id, 0), (ready.Id, 2)], listed.Value.Select(item => (item.Video.Id, item.CourseCount)));
        Assert.Equal(VideoScene.Now.AddDays(-1), scene.Library.AskedUploadingSince);
    }

    [Fact]
    public async Task Where_a_video_is_used_is_for_the_operation_to_read()
    {
        var scene = new VideoScene();
        var video = VideoScene.Video();
        var model = new TrainingWithVideo(Guid.NewGuid(), "Integração", null, null, null, null, null);
        scene.Library = new FakeVideoLibrary(scene.Journal, video) { Trainings = [model] };
        var asked = new TrainingsWithVideoQuery(video.Id, ListAsked.Of(null, null, null, null, null));

        var trainings = await new ListTrainingsWithVideo(scene.Access, scene.Library).HandleAsync(asked, default);
        var ofCompany = await new ListTrainingsWithVideo(new VideoScene(company: Guid.NewGuid()).Access, scene.Library).HandleAsync(asked, default);

        Assert.Equal(model, Assert.Single(trainings.Value.Items));
        Assert.False(ofCompany.IsSuccess);
    }

    [Fact]
    public async Task A_video_in_use_stays_and_the_refusal_says_where_it_is()
    {
        var scene = new VideoScene();
        var video = VideoScene.Video();
        scene.Library = new FakeVideoLibrary(scene.Journal, video) { Usage = new VideoUsage(Trainings: 2, DeliveredLessons: 5) };

        var deleted = await DeleteAsync(scene, video.Id);

        Assert.Equal(VideoErrors.InUse("2 treinamentos, treinamentos já entregues a empresas"), deleted.Error);
        Assert.Equal("1 treinamento", VideoWords.Places(new VideoUsage(Trainings: 1, DeliveredLessons: 0)));
        // its uses are read while nobody can put it in one more training
        Assert.Equal(["begin", "library:hold"], scene.Journal);
    }

    [Fact]
    public async Task A_video_is_only_gone_once_its_files_are_and_then_it_leaves_its_line()
    {
        var scene = new VideoScene();
        var video = scene.Keep(VideoScene.Video());

        Assert.True((await DeleteAsync(scene, video.Id)).IsSuccess);

        Assert.Equal(["begin", "library:hold", "library:delete", "storage:delete", "audit:learning.platform_course.video_deleted", "commit"], scene.Journal);
    }

    [Fact]
    public async Task A_video_that_is_not_there_leaves_no_line_and_no_file_is_touched()
    {
        var scene = new VideoScene();

        Assert.Equal(VideoErrors.NotFound, (await DeleteAsync(scene, Guid.NewGuid())).Error);

        Assert.Equal(["begin", "library:hold"], scene.Journal);
    }

    [Fact]
    public async Task A_name_is_kept_without_the_spaces_around_it()
    {
        var scene = new VideoScene();
        var video = scene.Keep(VideoScene.Video());
        var rename = new RenameVideo(scene.Changeable, scene.Library);

        Assert.True((await rename.HandleAsync(new RenameVideoCommand(video.Id, "  Altura "), default)).IsSuccess);
        Assert.Equal("Altura", scene.Library.Videos[video.Id].Title);
        Assert.Equal(VideoErrors.NameInvalid, (await rename.HandleAsync(new RenameVideoCommand(video.Id, new string('a', 201)), default)).Error);
        // the video first: a name is not judged for one that is not there
        Assert.Equal(VideoErrors.NotFound, (await rename.HandleAsync(new RenameVideoCommand(Guid.NewGuid(), " "), default)).Error);
    }

    [Fact]
    public async Task The_type_of_a_picture_is_read_from_the_picture_itself()
    {
        var scene = new VideoScene();
        var video = scene.Keep(VideoScene.Video());
        var set = new SetVideoPicture(scene.Changeable, scene.Pictures, scene.Clock);

        Assert.Equal(VideoScene.Now, (await set.HandleAsync(new SetVideoPictureCommand(video.Id, Png), default)).Value);
        Assert.Equal("image/png", scene.Pictures.Kept[video.Id].ContentType);
        Assert.Equal(VideoErrors.PictureSizeInvalid, (await set.HandleAsync(new SetVideoPictureCommand(video.Id, null), default)).Error);
        Assert.Equal(VideoErrors.PictureContentInvalid, (await set.HandleAsync(new SetVideoPictureCommand(video.Id, [1, 2, 3]), default)).Error);
        Assert.Equal(VideoErrors.NotFound, (await set.HandleAsync(new SetVideoPictureCommand(Guid.NewGuid(), null), default)).Error);
    }

    [Fact]
    public async Task A_picture_taken_off_is_no_longer_found()
    {
        var scene = new VideoScene();
        var video = scene.Keep(VideoScene.Video());
        scene.Pictures.Kept[video.Id] = new VideoPicture(Png, "image/png");
        var get = new GetVideoPicture(scene.Pictures);

        Assert.True((await get.HandleAsync(new GetVideoPictureQuery(video.Id), default)).IsSuccess);
        await new RemoveVideoPicture(scene.Changeable, scene.Pictures).HandleAsync(new RemoveVideoPictureCommand(video.Id), default);

        Assert.Equal(VideoErrors.PictureNotFound, (await get.HandleAsync(new GetVideoPictureQuery(video.Id), default)).Error);
    }

    [Fact]
    public async Task For_a_company_the_video_of_another_one_does_not_exist()
    {
        var company = Guid.NewGuid();
        var scene = new VideoScene(company);
        var own = scene.Keep(VideoScene.Video(owner: company));
        var operations = scene.Keep(VideoScene.Video());
        var rename = new RenameVideo(scene.Changeable, scene.Library);

        Assert.True((await rename.HandleAsync(new RenameVideoCommand(own.Id, "Altura", company), default)).IsSuccess);
        Assert.Equal(VideoErrors.NotFound, (await rename.HandleAsync(new RenameVideoCommand(operations.Id, "Altura", company), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await rename.HandleAsync(new RenameVideoCommand(own.Id, "Altura"), default)).Error);
    }

    private static Task<Result<Done>> DeleteAsync(VideoScene scene, Guid videoId) =>
        new DeleteVideo(scene.Access, scene.Library, scene.Library, scene.Storage, scene.Changes).HandleAsync(new DeleteVideoCommand(videoId), default);
}
