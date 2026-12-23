using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.SipatPrograms;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.SipatPrograms;

/// <summary>The ready programs the operation keeps to give to the companies.</summary>
public sealed class SipatProgramTests
{
    private readonly CatalogScene scene = new();
    private readonly FakeSipatPrograms programs;

    public SipatProgramTests() => programs = new FakeSipatPrograms(scene.Journal);

    [Fact]
    public async Task A_program_is_kept_changed_and_deleted_each_with_its_line()
    {
        var day = new ProgramDay(Guid.NewGuid(), "Altura", null, null, [scene.Video().Id], []);

        var made = await Create(scene).HandleAsync(new CreateSipatProgramCommand(new SipatProgramDraft(" SIPAT 2027 ", [day])), default);
        var changed = await Update(scene).HandleAsync(new UpdateSipatProgramCommand(made.Value.Id, new SipatProgramDraft("SIPAT", [day])), default);
        Assert.True((await Delete(scene).HandleAsync(new DeleteSipatProgramCommand(made.Value.Id), default)).IsSuccess);

        Assert.Equal(("SIPAT 2027", scene.Clock.GetUtcNow()), (made.Value.Title, made.Value.CreatedAt));
        Assert.Equal((made.Value.Id, "SIPAT", made.Value.CreatedAt), (changed.Value.Id, changed.Value.Title, changed.Value.CreatedAt));
        Assert.Equal(
            ["begin", "program:add", "audit:learning.program.created", "commit",
                "begin", "program:update", "audit:learning.program.updated", "commit",
                "begin", "program:delete", "audit:learning.program.deleted", "commit"],
            scene.Journal);
        Assert.All(scene.Audit.Records, line => Assert.Equal(("sipat_program", made.Value.Id.ToString("D")), (line.SubjectType, line.SubjectId)));
    }

    [Fact]
    public async Task What_is_wrong_is_said_before_the_program_is_looked_for()
    {
        var day = new ProgramDay(Guid.NewGuid(), "Altura", null, null, [scene.Video().Id], []);
        async Task<DomainError> Refused(string? title, params ProgramDay[] days) =>
            (await Update(scene).HandleAsync(new UpdateSipatProgramCommand(Guid.NewGuid(), new SipatProgramDraft(title, days)), default)).Error;

        Assert.Equal(SipatProgramErrors.TitleInvalid, await Refused(" "));
        Assert.Equal(SipatProgramErrors.TitleInvalid, await Refused(new string('a', 201)));
        Assert.Equal(ProgramDayErrors.CountInvalid, await Refused("SIPAT"));
        Assert.Equal(SipatProgramErrors.NotFound, await Refused("SIPAT", day));
        Assert.Equal(SipatProgramErrors.NotFound, (await Delete(scene).HandleAsync(new DeleteSipatProgramCommand(Guid.NewGuid()), default)).Error);
        Assert.Equal(["begin", "program:delete"], scene.Journal);
    }

    [Fact]
    public async Task They_are_the_operations()
    {
        var inside = new CatalogScene(Guid.NewGuid());
        var draft = new SipatProgramDraft("SIPAT", []);

        Assert.Equal(CatalogErrors.Forbidden, (await new ListSipatPrograms(inside.Access, programs).HandleAsync(new ListSipatProgramsQuery(), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Create(inside).HandleAsync(new CreateSipatProgramCommand(draft), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Update(inside).HandleAsync(new UpdateSipatProgramCommand(Guid.NewGuid(), draft), default)).Error);
        Assert.Equal(CatalogErrors.Forbidden, (await Delete(inside).HandleAsync(new DeleteSipatProgramCommand(Guid.NewGuid()), default)).Error);
        Assert.Empty(inside.Journal);
    }

    private CreateSipatProgram Create(CatalogScene at) => new(at.Access, new SipatProgramRules(at.Access, at.DayRules), programs, at.Changes);

    private UpdateSipatProgram Update(CatalogScene at) => new(at.Access, new SipatProgramRules(at.Access, at.DayRules), programs, at.Changes);

    private DeleteSipatProgram Delete(CatalogScene at) => new(at.Access, programs, at.Changes);
}
