using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>
/// The changes of a company's last open day were only a text in the audit. The migration that gave them a table copies the ones
/// it understands, the page of the company says the same words as before, and a line it does not understand stops nothing.
/// </summary>
public sealed class AccessChangesMigrationTests
{
    private const string Before = "20270203130000_AddPartnerDemoIndex";

    private static readonly DateTimeOffset First = new(2027, 1, 10, 12, 0, 0, TimeSpan.Zero);

    [DockerFact]
    public async Task The_changes_in_the_audit_are_copied_and_say_the_same_words()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(postgres.GetConnectionString(), npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName))
            .Options;
        var company = Guid.NewGuid();
        string[] understood =
        [
            "sem prazo→2027-02-09 · compra",
            "2027-02-09→2027-03-11 · renovação",
            "2027-03-11→2027-02-09 · renovação desfeita",
            "2027-02-09→2027-01-20 · renovação desfeita (só os dias desta renovação)",
            "2027-01-20→2027-04-01 · Pedido da Aurora · por telefone · reabertura",
            "2027-04-01→2027-05-01 · reabertura",
            "2027-05-01→sem prazo",
        ];

        await using (var db = new PlatformDbContext(options))
        {
            await db.GetService<IMigrator>().MigrateAsync(Before);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO tenancy."Tenants" ("Id", "Key", "Name", "PrimaryColor", "SecondaryColor", "CreatedAt", "IsActive", "Plan")
                VALUES ({company}, 'aurora', 'Aurora', '#123456', '#654321', now(), true, 3)
                """);
            foreach (var (detail, day) in understood.Select((detail, day) => (detail, day)))
                await WriteAsync(db, company, detail, First.AddDays(day));
            // a line without its text, one that is no change, a day no calendar has, and one of a company that is gone
            foreach (var (of, detail) in new[] { (company, null), (company, "registro antigo · reabertura"), (company, "2027-02-30→2027-03-01"), (Guid.NewGuid(), "sem prazo→2027-02-09") })
                await WriteAsync(db, of, detail, First.AddDays(90));
        }

        await using (var db = new PlatformDbContext(options))
        {
            await db.Database.MigrateAsync();

            var changes = await new EfCompanyRenewalHistory(db).ChangesAsync(company, reopeningsOnly: false, 50, CancellationToken.None);
            Assert.Equal(understood.Reverse(), changes.Select(change => change.Detail));
            Assert.Equal(understood.Length, await db.CompanyAccessChanges.CountAsync());
            Assert.Equal(
                [AccessOrigin.Operation, AccessOrigin.Operation, AccessOrigin.Operation, AccessOrigin.RenewalDaysTaken, AccessOrigin.RenewalUndone, AccessOrigin.Renewal, AccessOrigin.Purchase],
                changes.Select(change => change.Origin));
            Assert.Equal(["2027-05-01", "2027-04-01"],
                (await new EfCompanyRenewalHistory(db).ChangesAsync(company, reopeningsOnly: true, 50, CancellationToken.None)).Select(change => $"{change.After:yyyy-MM-dd}"));
        }
    }

    private static Task WriteAsync(PlatformDbContext db, Guid company, string? detail, DateTimeOffset at) => db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT INTO audit."AuditEntries" ("Id", "ActorId", "TenantId", "Action", "SubjectType", "SubjectId", "OccurredAt", "Detail")
        VALUES ({Guid.NewGuid()}, 'operator-1', {company}, 'tenant.access_until', 'tenant', {company.ToString("D")}, {at}, nullif({detail ?? string.Empty}, ''))
        """);
}
