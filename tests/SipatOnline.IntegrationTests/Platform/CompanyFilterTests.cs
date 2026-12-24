using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Auditing;
using SipatOnline.Infrastructure.Context;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.IntegrationTests.Platform;

/// <summary>
/// The global company filter, table by table: every table with a company column has it, every table without one is
/// platform data or is reached through a parent that has it, each filter turns into SQL, and on a real database a company
/// sees its rows (and the platform's) while the operation sees every company.
/// </summary>
public sealed class CompanyFilterTests
{
    /// <summary>The tables with no company column, and why they need no filter of their own.</summary>
    private static readonly IReadOnlyDictionary<string, string> WithoutColumn = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["CaptionQueueStateEntity"] = "platform: the caption queue's own state",
        ["ChatBlockedWordEntity"] = "platform: the words the operation blocks in every chat",
        ["CourseCategoryEntity"] = "platform: the operation's categories",
        ["DataProtectionKey"] = "platform: the keys of the cookies",
        ["DirectSaleEntity"] = "platform: the sales the operation writes down by hand, for its finance; they outlive the company",
        ["GameImageEntity"] = "platform: the pictures of the operation's games",
        ["GameSubjectLinkEntity"] = "reached through its game",
        ["HelpArticleEntity"] = "platform: the operation's questions and answers",
        ["IdentityRole<Guid>"] = "sign-in: the roles",
        ["IdentityRoleClaim<Guid>"] = "sign-in: reached through its role",
        ["IdentityUserClaim<Guid>"] = "sign-in: reached through its person",
        ["IdentityUserLogin<Guid>"] = "sign-in: reached through its person",
        ["IdentityUserRole<Guid>"] = "sign-in: reached through its person",
        ["IdentityUserToken<Guid>"] = "sign-in: reached through its person",
        ["LoginAttemptWindowEntity"] = "platform: counted by login, before the company is known",
        ["PlanSubjectExclusionEntity"] = "platform: what each plan leaves out",
        ["PlatformCourseCoverEntity"] = "reached through its course",
        ["PlatformCourseLessonEntity"] = "reached through its course",
        ["PlatformCourseModuleLinkEntity"] = "reached through its course",
        ["PlatformCourseVideoLinkEntity"] = "reached through its course",
        ["PlatformVideoCaptionEntity"] = "reached through its video",
        ["PlatformVideoCastEntity"] = "reached through its video",
        ["PlatformVideoCheckpointEntity"] = "reached through its video",
        ["PlatformVideoDubEntity"] = "reached through its video",
        ["PlatformVideoThumbnailEntity"] = "reached through its video",
        ["PlaybackGrantEntity"] = "one person's grant, found by its id and the person",
        ["QuoteRequestEntity"] = "platform: the quotes made on the public site, before there is a company",
        ["MarketCompanyEntity"] = "platform: the companies of the market the operation notes on its map, none of them a client",
        ["CompanyLetterEntity"] = "platform: what the operation wrote to the companies of its map, the market's included",
        ["PaymentAccountEntity"] = "platform: the account that charges for the public site, sealed",
        ["SiteMailEntity"] = "platform: the e-mails of the public site, about an order or a quote that has no company yet",
        ["SiteOrderEntity"] = "platform: the purchases made on the public site; each one opens its company",
        ["SipatProgramEntity"] = "platform: the operation's programs",
        ["TenantEntity"] = "the companies themselves",
        ["VideoConversionJobEntity"] = "background: the conversion of a video",
        ["VideoSubjectEntity"] = "platform: the assuntos",
        ["VideoSubjectLinkEntity"] = "platform: a video's assuntos",
    };

    [Fact]
    public void Every_table_with_a_company_column_has_the_company_filter()
    {
        using var context = new PlatformDbContextFactory().CreateDbContext([]);
        var wrong = Roots(context)
            .Where(entity => (entity.FindDeclaredQueryFilter(CompanyFilter.Name) is not null) !=
                (CompanyFilter.Column(entity) is not null && !CompanyFilter.LeftOut.ContainsKey(entity.ClrType)))
            .Select(entity => entity.DisplayName())
            .ToList();

        Assert.Empty(wrong);
        Assert.Contains(Roots(context), entity => entity.DisplayName() == "PlatformIdentityUser" && entity.FindDeclaredQueryFilter(CompanyFilter.Name) is null);
    }

    [Fact]
    public void Every_table_without_a_company_column_says_why()
    {
        using var context = new PlatformDbContextFactory().CreateDbContext([]);
        var without = Roots(context)
            .Where(entity => CompanyFilter.Column(entity) is null)
            .Select(entity => entity.DisplayName())
            .Order(StringComparer.Ordinal);

        Assert.Equal(WithoutColumn.Keys.Order(StringComparer.Ordinal), without);
    }

    [Fact]
    public void Every_filter_turns_into_sql_with_and_without_a_company()
    {
        var options = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql("Host=localhost;Database=filter;Username=filter")
            .Options;
        using var operation = new PlatformDbContext(options);
        using var company = new PlatformDbContext(options, new FixedCompany(Guid.NewGuid()));

        foreach (var entity in Roots(company).Where(entity => entity.FindDeclaredQueryFilter(CompanyFilter.Name) is not null))
        {
            var column = CompanyFilter.Column(entity)!.Name;
            var sql = Query(company, entity).ToQueryString();
            var where = sql.IndexOf("WHERE", StringComparison.Ordinal);
            Assert.True(where >= 0, $"{entity.DisplayName()} has no WHERE for a company:\n{sql}");
            Assert.Contains($"\"{column}\"", sql[where..], StringComparison.Ordinal);
            Assert.NotEmpty(Query(operation, entity).ToQueryString());
        }
    }

    [DockerFact]
    public async Task A_company_sees_its_rows_and_the_platform_s_and_the_operation_sees_every_company()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        var token = CancellationToken.None;
        var first = SipatOnlineApiFactory.DefaultTenantId;
        var other = Guid.NewGuid();
        var otherUnit = Guid.NewGuid();

        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(token);
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            db.Tenants.Add(new TenantEntity
            {
                Id = other,
                Key = "outra-empresa",
                Name = "Outra empresa",
                PrimaryColor = TenantBranding.DefaultPrimaryColor,
                SecondaryColor = TenantBranding.DefaultSecondaryColor,
                CreatedAt = DateTimeOffset.UtcNow,
                IsActive = true
            });
            db.CompanyUnits.AddRange(Unit(Guid.NewGuid(), first, "Filtro A"), Unit(otherUnit, other, "Filtro B"));
            db.AuditEntries.AddRange(Entry(null, "filter.platform"), Entry(first, "filter.first"), Entry(other, "filter.other"));
            await db.SaveChangesAsync(token);
        }

        using (var scope = factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IRequestTenantContext>().SetCurrentTenant(new TenantId(first));
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();

            var units = await db.CompanyUnits.AsNoTracking().ToListAsync(token);
            Assert.Contains(units, unit => unit.Name == "Filtro A");
            Assert.All(units, unit => Assert.Equal(first, unit.TenantId));
            Assert.Null(await db.CompanyUnits.FindAsync([otherUnit], token));

            var actions = await db.AuditEntries.AsNoTracking().Where(entry => entry.Action.StartsWith("filter.")).Select(entry => entry.Action).ToListAsync(token);
            Assert.Equal(new[] { "filter.first", "filter.platform" }, actions.Order(StringComparer.Ordinal));

            Assert.Contains(await db.CompanyUnits.AsNoTracking().AcrossCompanies().ToListAsync(token), unit => unit.Id == otherUnit);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
            var companies = await db.CompanyUnits.AsNoTracking().Where(unit => unit.Name.StartsWith("Filtro")).Select(unit => unit.TenantId).ToListAsync(token);
            Assert.Equal(new[] { first, other }.Order(), companies.Order());
            Assert.Equal(3, await db.AuditEntries.CountAsync(entry => entry.Action.StartsWith("filter."), token));
        }
    }

    private static IEnumerable<IEntityType> Roots(PlatformDbContext context) =>
        context.Model.GetEntityTypes().Where(entity => entity.BaseType is null && !entity.IsOwned());

    private static IQueryable Query(PlatformDbContext context, IEntityType entity) =>
        (IQueryable)typeof(DbContext).GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!
            .MakeGenericMethod(entity.ClrType)
            .Invoke(context, null)!;

    private static CompanyUnitEntity Unit(Guid id, Guid company, string name) => new()
    {
        Id = id,
        TenantId = company,
        Name = name,
        NameKey = name.ToLowerInvariant(),
        IsActive = true,
        CreatedAt = DateTimeOffset.UtcNow
    };

    private static AuditEntryEntity Entry(Guid? company, string action) => new()
    {
        Id = Guid.NewGuid(),
        ActorId = "filter-test",
        TenantId = company,
        Action = action,
        SubjectType = "filter",
        SubjectId = action,
        OccurredAt = DateTimeOffset.UtcNow
    };

    private sealed class FixedCompany(Guid company) : ITenantContext
    {
        public TenantId? CurrentTenantId { get; } = new TenantId(company);
    }
}
