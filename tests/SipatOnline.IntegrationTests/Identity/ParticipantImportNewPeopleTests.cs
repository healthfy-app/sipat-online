using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;
using Xunit.Abstractions;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>
/// People who are new in the company come in with standardized data, their logins, sectors and training days, after a
/// dry run that saves nothing.
/// </summary>
public sealed class ParticipantImportNewPeopleTests(ITestOutputHelper output) : ParticipantImportScene
{
    [DockerFact]
    public async Task DryRun_ReportsAndSavesNothing()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var before = await CountUsersAsync(factory);

        var result = await ImportOkAsync(admin, token, true,
            Row(2, "Carlos Pereira"), Row(3, "Beatriz Lima"), Row(4, "Rui Costa"));

        Assert.Equal(3, result.Created);
        Assert.Empty(result.Rejected);
        Assert.Equal(["carlos.pereira", "beatriz.lima", "rui.costa"], result.Credentials.Select(item => item.Login).ToArray());
        Assert.Equal(before, await CountUsersAsync(factory));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        Assert.False(await db.AuditEntries.AnyAsync(entry => entry.Action == "identity.users.imported"));
    }

    [DockerFact]
    public async Task Import_CreatesWithStandardizedData()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var sector = (await AddSectorsAsync(admin, token, "Tecnologia da Informação")).Single();

        var result = await ImportOkAsync(admin, token, false,
            Row(2, "MARIA DAS GRAÇAS") with { RegistrationNumber = "12.345-6", Sector = "tecnologia da informacao" });

        Assert.Equal(1, result.Created);
        Assert.Equal(new ImportCredential(2, "Maria das Graças", "123456"), Assert.Single(result.Credentials));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var user = await db.Users.SingleAsync(account => account.EmployeeIdentifier == "123456");
            Assert.Equal("Maria das Graças", user.DisplayName);
            Assert.Equal("123456", user.RegistrationNumber);
            Assert.Equal(sector.Id, user.SectorId);
            Assert.True(user.IsActive);
            var audit = await db.AuditEntries.SingleAsync(entry => entry.Action == "identity.users.imported");
            Assert.Equal("created=1;updated=0", audit.SubjectId);
        }

        using var participant = CreateClient(factory);
        await SignInAsync(participant, "123456", Password);
    }

    [DockerFact]
    public async Task Import_GeneratesLoginsWithoutCollision()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await ProvisionAsync(admin, token, "maria.silva", "Maria Aparecida Silva");

        var result = await ImportOkAsync(admin, token, false, Row(2, "Maria Silva"), Row(3, "Maria Souza Silva"));

        Assert.Equal(2, result.Created);
        Assert.Equal(["maria.silva2", "maria.silva3"], result.Credentials.Select(item => item.Login).ToArray());
        using var participant = CreateClient(factory);
        await SignInAsync(participant, "maria.silva3", Password);
    }

    [DockerFact]
    public async Task Import_UnknownSector_JoinsTheCompanyList()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await AddSectorsAsync(admin, token, "Produção");

        var result = await ImportOkAsync(admin, token, false,
            Row(2, "Carlos Pereira") with { Sector = "producao" },
            Row(3, "Beatriz Lima") with { Sector = "Marketing" });

        // a sector the company already has is matched; a new one is added with the import
        Assert.Equal(2, result.Created);
        Assert.Empty(result.Rejected);
        Assert.Equal(["Marketing"], result.NewSectors);
    }

    [DockerFact]
    public async Task Import_MissingUnitAndSector_HoldsNobodyBack()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        await ProvisionAsync(admin, token, "Joao-Existente", "Joao Existente");

        var result = await ImportOkAsync(admin, token, false,
            Row(2, "Ana Nova"),
            new ImportRow(3, null, "Joao-Existente", null, "Joao@Empresa.com.br", null, null, null, null));

        // no field is required of anyone: a person without a unit and a sector comes in all the same
        Assert.Equal(1, result.Created);
        Assert.Equal(1, result.Updated);
        Assert.Empty(result.Rejected);
        var user = await FindUserAsync(factory, "Joao-Existente");
        Assert.Equal("joao@empresa.com.br", user.Email);
        Assert.Equal("JOAO@EMPRESA.COM.BR", user.NormalizedEmail);
        Assert.Null(user.SectorId);
    }

    [DockerFact]
    public async Task Import_NewPersonGetsPublishedTrainingDays()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres, developmentSampleEnabled: true);
        var (admin, token) = await SignInAdminAsync(factory);

        var result = await ImportOkAsync(admin, token, false, Row(2, "Rita Gomes"));

        Assert.Equal(1, result.Created);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var rita = await db.Users.SingleAsync(user => user.EmployeeIdentifier == "rita.gomes");
        var demo = await db.Users.SingleAsync(user => user.EmployeeIdentifier == "participant-demo");
        var expected = await db.LearningAssignments.Where(item => item.ParticipantId == demo.Id && item.RevokedAt == null)
            .Select(item => item.TrackId).OrderBy(id => id).ToListAsync();
        var actual = await db.LearningAssignments.Where(item => item.ParticipantId == rita.Id && item.RevokedAt == null)
            .Select(item => item.TrackId).OrderBy(id => id).ToListAsync();
        Assert.NotEmpty(expected);
        Assert.Equal(expected, actual);
    }

    [DockerFact]
    public async Task Import_600NewPeople_FinishesWellUnderTheTimeout()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres);
        var (admin, token) = await SignInAdminAsync(factory);
        var rows = Enumerable.Range(2, 600).Select(index => Row(index, $"Pessoa {index}") with { RegistrationNumber = $"M{index}" }).ToArray();

        // the preview reads the whole sheet; the save goes in chunks of 100, as the front sends it
        var preview = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(600, (await ImportOkAsync(admin, token, true, rows)).Created);
        preview.Stop();
        output.WriteLine($"processors={Environment.ProcessorCount}; preview of 600 in {preview.Elapsed.TotalSeconds:F1} s");

        var created = 0;
        var slowest = TimeSpan.Zero;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (var chunk in rows.Chunk(100))
        {
            var chunkWatch = System.Diagnostics.Stopwatch.StartNew();
            var result = await ImportOkAsync(admin, token, false, chunk);
            chunkWatch.Stop();
            output.WriteLine($"chunk of {chunk.Length} saved in {chunkWatch.Elapsed.TotalSeconds:F1} s");
            Assert.Empty(result.Rejected);
            created += result.Created;
            if (chunkWatch.Elapsed > slowest) slowest = chunkWatch.Elapsed;
        }
        watch.Stop();

        output.WriteLine($"600 new people saved in {watch.Elapsed.TotalSeconds:F1} s; slowest chunk {slowest.TotalSeconds:F1} s");
        Assert.Equal(600, created);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), $"took {watch.Elapsed.TotalSeconds:F1} s");
        using var participant = CreateClient(factory);
        await SignInAsync(participant, "M601", Password);
    }

    [DockerFact]
    public async Task Import_NewPeopleOfAChunk_GetTheDaysAndNobodyElseIsTouched()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = await CreateFactoryAsync(postgres, developmentSampleEnabled: true);
        var (admin, token) = await SignInAdminAsync(factory);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            // someone who had a day taken away on purpose must not get it back because others were imported
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var demo = await db.Users.SingleAsync(user => user.EmployeeIdentifier == "participant-demo");
            var assignment = await db.LearningAssignments.FirstAsync(item => item.ParticipantId == demo.Id);
            db.LearningAssignments.Remove(assignment);
            await db.SaveChangesAsync();
        }

        var result = await ImportOkAsync(admin, token, false, Row(2, "Rita Gomes"), Row(3, "Davi Gomes"));

        Assert.Equal(2, result.Created);
        await using var check = factory.Services.CreateAsyncScope();
        var context = check.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var demoId = (await context.Users.SingleAsync(user => user.EmployeeIdentifier == "participant-demo")).Id;
        var ritaId = (await context.Users.SingleAsync(user => user.EmployeeIdentifier == "rita.gomes")).Id;
        var davi = (await context.Users.SingleAsync(user => user.EmployeeIdentifier == "davi.gomes")).Id;
        var demoCount = await context.LearningAssignments.CountAsync(item => item.ParticipantId == demoId);
        var ritaCount = await context.LearningAssignments.CountAsync(item => item.ParticipantId == ritaId);
        Assert.True(ritaCount > 0);
        Assert.Equal(ritaCount, await context.LearningAssignments.CountAsync(item => item.ParticipantId == davi));
        Assert.Equal(ritaCount - 1, demoCount);
    }
}
