using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Subjects;

/// <summary>The list of assuntos, and the ones each video and each game is in.</summary>
public sealed class SubjectTests
{
    private static readonly VideoSubject Fire = new(Guid.NewGuid(), "Incêndio");

    private readonly CatalogScene scene = new();
    private readonly FakeSubjects subjects = new(Fire);

    [Fact]
    public async Task A_name_already_on_the_list_gives_back_that_assunto()
    {
        var create = new CreateSubject(scene.Access, subjects, scene.Changes);

        var again = await create.HandleAsync(new CreateSubjectCommand("  INCÊNDIO "), default);
        var other = await create.HandleAsync(new CreateSubjectCommand("  Trabalho   em  altura "), default);

        Assert.Equal((Fire, false), (again.Value.Subject, again.Value.IsNew));
        Assert.Equal(("Trabalho em altura", true), (other.Value.Subject.Name, other.Value.IsNew));
        Assert.Equal([Fire, other.Value.Subject], subjects.Listed);
        Assert.Equal(SubjectErrors.NameRequired, (await create.HandleAsync(new CreateSubjectCommand(" "), default)).Error);
        Assert.Equal(SubjectErrors.NameTooLong, (await create.HandleAsync(new CreateSubjectCommand(new string('a', 201)), default)).Error);
    }

    [Fact]
    public async Task A_game_goes_only_into_assuntos_of_the_list()
    {
        var game = scene.Game();
        var set = new SetGameSubjects(scene.Access, scene.Games, subjects, subjects, scene.Changes);

        Assert.Equal([Fire.Id], (await set.HandleAsync(new SetGameSubjectsCommand(game.Id, [Fire.Id, Fire.Id]), default)).Value.SubjectIds);
        Assert.Equal(SubjectErrors.NotListed, (await set.HandleAsync(new SetGameSubjectsCommand(game.Id, [Guid.NewGuid()]), default)).Error);
        Assert.Equal(GameErrors.ModuleNotFound, (await set.HandleAsync(new SetGameSubjectsCommand(Guid.NewGuid(), [Fire.Id]), default)).Error);
        Assert.Single(subjects.OfGames);
    }

    [Fact]
    public async Task Many_videos_change_at_once_when_what_comes_in_is_on_the_list()
    {
        var (old, one, other) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        subjects.OfVideos.Add((one, old));
        var change = new ChangeVideosSubjects(scene.Access, subjects, subjects, scene.Changes);

        Assert.True((await change.HandleAsync(new ChangeVideosSubjectsCommand([one, other, one], [Fire.Id], [old]), default)).IsSuccess);
        Assert.Equal([(one, Fire.Id), (other, Fire.Id)], subjects.OfVideos.OrderBy(row => row.VideoId == other));
        Assert.Equal(SubjectErrors.NotListed,
            (await change.HandleAsync(new ChangeVideosSubjectsCommand([one], [Guid.NewGuid()], null), default)).Error);
        Assert.Equal(VideoErrors.TooManyAtOnce,
            (await change.HandleAsync(new ChangeVideosSubjectsCommand([.. Enumerable.Range(0, 1001).Select(_ => Guid.NewGuid())], [Fire.Id], null), default)).Error);
        Assert.Equal(2, subjects.OfVideos.Count);
    }

    [Fact]
    public async Task An_assunto_leaves_the_list_once()
    {
        var delete = new DeleteSubject(scene.Access, subjects, scene.Changes);

        Assert.True((await delete.HandleAsync(new DeleteSubjectCommand(Fire.Id), default)).IsSuccess);
        Assert.Equal(SubjectErrors.NotFound, (await delete.HandleAsync(new DeleteSubjectCommand(Fire.Id), default)).Error);
    }

    [Fact]
    public async Task The_list_is_the_operations()
    {
        var access = new CatalogScene(Guid.NewGuid()).Access;

        Assert.Equal(CatalogErrors.Forbidden, (await new ListSubjects(access, subjects).HandleAsync(new ListSubjectsQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new ListVideoSubjects(access, subjects).HandleAsync(new ListVideoSubjectsQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new ListGameSubjects(access, subjects).HandleAsync(new ListGameSubjectsQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new CreateSubject(access, subjects, scene.Changes).HandleAsync(new CreateSubjectCommand("Altura"), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await new DeleteSubject(access, subjects, scene.Changes).HandleAsync(new DeleteSubjectCommand(Fire.Id), default)).Error);
        Assert.Equal([Fire], subjects.Listed);
    }
}
