using System.Text.RegularExpressions;
using SipatOnline.ArchitectureTests.Scoreboard;

namespace SipatOnline.ArchitectureTests;

/// <summary>
/// The modules share one database context, so nothing but this keeps one from changing what another owns: each writes only its
/// own tables, and reads a row of another without tracking it (one that is tracked is saved with whatever was changed in it).
/// </summary>
public sealed partial class ModuleWriteTests
{
    /// <summary>File → the tables of other modules it writes. A new line is a decision of its own, at the reviewer's sight.</summary>
    private static readonly IReadOnlyDictionary<string, string[]> Listed = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        // ADR 0001, "Ajuste guardado na linha da empresa": each column is of the module that uses it, and only that module writes it
        ["Engagement/Chat/EfChatSwitches.cs"] = ["CompanyUnits", "Tenants"],
        ["Engagement/Comments/EfCommentDirectory.cs"] = ["Tenants"],
        ["Learning/Certificates/EfCertificateLogoStore.cs"] = ["Tenants"],
        ["Learning/Certificates/EfCertificateTemplateStore.cs"] = ["Tenants"],
        ["Learning/CompanyVideos/EfCompanyVideoAccounts.cs"] = ["Tenants"],
        ["Learning/Ranking/EfRankingSettingsStore.cs"] = ["Tenants"],
        // ADR 0002: a training is born with who it is for, in the same transaction as its record; from then on that is of Learning
        ["Sipats/Persistence/EfSipatEventStore.cs"] = ["SipatEventTargets"],
    };

    /// <summary>The files that hand a row to the context itself, which does not say whose it is. Each was read: the row is of its own module.</summary>
    private static readonly string[] HandedToTheContext =
    [
        "Identity/Persistence/CompanyListRows.cs", // a unit or a sector
        "Identity/Persistence/EfProfileStore.cs", // the picture or the character of a person
    ];

    [Fact]
    public void Each_module_writes_only_its_own_tables()
    {
        var owners = TableOwners.Read();
        var found = Infrastructure()
            .Select(file => (file.Name, Tables: ContextWrites.Tables(file.Code)
                .Where(table => owners.GetValueOrDefault(table, file.Module) != file.Module).Distinct().Order(StringComparer.Ordinal).ToArray()))
            .Where(file => file.Tables.Length > 0)
            .ToDictionary(file => file.Name, file => file.Tables, StringComparer.Ordinal);

        Assert.Equal(Told(Listed), Told(found));
    }

    [Fact]
    public void A_row_is_handed_to_its_own_set_and_not_to_the_context() =>
        Assert.Equal(HandedToTheContext, Infrastructure().Where(file => ContextWrites.HandsToTheContext(file.Code)).Select(file => file.Name).Order(StringComparer.Ordinal));

    /// <summary>So a row read with the ones it points at (<c>Include</c>) brings only rows of its own module.</summary>
    [Fact]
    public void No_row_points_at_a_row_of_another_module()
    {
        var entities = TableOwners.Entities();

        Assert.Empty(TableOwners.Files().SelectMany(file => Pointer().Matches(file.Text).Select(match => match.Groups[1].Value)
            .Where(entity => entities.GetValueOrDefault(entity, file.Module) != file.Module).Select(entity => $"{file.Module} → {entity}")));
    }

    [Theory]
    [InlineData("class A(PlatformDbContext db) { void B() => db.Tenants.Add(row); }")]
    [InlineData("class A(PlatformDbContext data) { void B() => data.Tenants.Remove(row); }")]
    [InlineData("var context = services.GetRequiredService<PlatformDbContext>(); context.Tenants.Where(x => x.Off).ExecuteDelete();")]
    [InlineData("await services.GetRequiredService<PlatformDbContext>().Tenants.ExecuteUpdateAsync(set => set);")]
    [InlineData("class A(PlatformDbContext db) { void B() { var row = db.Tenants.Single(x => x.Id == id); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var rows = await db.Tenants.Where(x => x.Off).ToHashSetAsync(token); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { await foreach (var row in db.Tenants.AsAsyncEnumerable()) row.Off = true; } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { foreach (var row in db.Tenants.Where(x => x.Off)) { row.Off = false; } } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var row = await (from item in db.Tenants where item.Off select item).SingleAsync(token); } }")]
    [InlineData("class A(PlatformDbContext db) { IQueryable<TenantEntity> Off() => db.Tenants.Where(x => x.Off); void B() { var rows = Off().ToList(); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var off = db.Tenants.Where(x => x.Off); if (some) { off = off.Take(1); } var rows = off.ToList(); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var row = await db.Tenants.Where(x => db.CompanyUnits.Select(o => o.TenantId).Contains(x.Id)).SingleAsync(token); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var row = db.Tenants.Where(x => db.CompanyUnits.Select(o => o.TenantId).First() == x.Id).Single(); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { foreach (var row in db.Tenants.Where(x => db.CompanyUnits.Select(o => o.TenantId).Contains(x.Id))) { row.Off = false; } } }")]
    [InlineData("""db.Database.ExecuteSqlAsync($"update tenancy.\"Tenants\" set \"Off\" = true");""")]
    [InlineData("""db.Database.ExecuteSqlAsync($"MERGE INTO \"tenancy\".\"Tenants\" AS kept");""")]
    public void No_way_of_writing_goes_unseen(string code) => Assert.Contains("Tenants", ContextWrites.Tables(code));

    [Theory]
    [InlineData("class A(PlatformDbContext db) { void B() { var names = await db.Tenants.Select(x => x.Name).ToListAsync(token); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var row = await db.Tenants.AsNoTracking().SingleAsync(token); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var row = await (from x in db.Tenants select new { x.Name }).SingleAsync(token); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var rows = db.Tenants.Where(x => x.Off).Select(x => new { x.Name, Unit = db.CompanyUnits.Where(o => o.TenantId == x.Id).First() }).ToList(); } }")]
    [InlineData("class A(PlatformDbContext db) { void B() { var off = db.Tenants.Where(x => x.Off); } void C() { var off = Known(); var rows = off.ToList(); } }")]
    [InlineData("""db.Database.ExecuteSqlAsync($"SELECT 1 FROM tenancy.\"Tenants\" FOR NO KEY UPDATE");""")]
    public void Reading_without_keeping_the_row_is_not_writing(string code) => Assert.DoesNotContain("Tenants", ContextWrites.Tables(code));

    [Theory]
    [InlineData("class A(PlatformDbContext db) { void B() => db.Add(row); }")]
    [InlineData("class A(PlatformDbContext kept) { void B() => kept.Set<TenantEntity>().Add(row); }")]
    [InlineData("class A(PlatformDbContext db) { void B() => db.Entry(row).State = EntityState.Modified; }")]
    [InlineData("class A(PlatformDbContext db) { void B() => db.Entry(row).Property(x => x.Off).CurrentValue = true; }")]
    public void Nor_handing_a_row_to_the_context(string code) => Assert.True(ContextWrites.HandsToTheContext(code));

    private static IEnumerable<(string Module, string Name, string Code)> Infrastructure() => RepositoryFiles.Source(".cs")
        .Select(path => (Path: path, Place: InfrastructureOf().Match(path))).Where(file => file.Place.Success)
        .Select(file => (file.Place.Groups["module"].Value, $"{file.Place.Groups["module"].Value}/{file.Place.Groups["rest"].Value}", RepositoryFiles.Read(file.Path)));

    private static IEnumerable<string> Told(IReadOnlyDictionary<string, string[]> writes) =>
        writes.OrderBy(file => file.Key, StringComparer.Ordinal).Select(file => $"{file.Key}: {string.Join(", ", file.Value)}");

    [GeneratedRegex(@"^src/Modules/(?<module>\w+)/Infrastructure/[^/]+/(?<rest>.+)$")]
    private static partial Regex InfrastructureOf();

    [GeneratedRegex(@"\bpublic (?:virtual |required )*(?:\w+<)?(\w+Entity)\??>?\s+\w+\s*\{")]
    private static partial Regex Pointer();
}
