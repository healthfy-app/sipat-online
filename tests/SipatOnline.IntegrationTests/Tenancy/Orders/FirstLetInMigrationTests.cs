using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.IntegrationTests.Support;

namespace SipatOnline.IntegrationTests.Tenancy.Orders;

/// <summary>
/// An order keeps when its company came in for the first time. Of the orders that were there before the column, only the ones
/// whose company never came in are left without it: those have their thirty days the day the operation lets them in.
/// </summary>
public sealed class FirstLetInMigrationTests
{
    private const string Before = "20270204160100_AddVideoCasts";

    private static readonly DateTimeOffset Moved = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    [DockerFact]
    public async Task An_order_whose_company_has_already_come_in_keeps_the_moment()
    {
        await using var postgres = await TestDatabase.CreateEmptyAsync();
        await using var db = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(postgres.ConnectionString, npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName))
            .Options);

        await db.GetService<IMigrator>().MigrateAsync(Before);
        await BuyAsync(db);
        await db.Database.MigrateAsync();

        var orders = (await db.SiteOrders.AsNoTracking().ToListAsync()).OrderBy(order => order.Key, StringComparer.Ordinal).ToList();
        Assert.Equal(["blocked-before-the-term", "blocked-with-a-day", "open"], orders.Where(order => order.LetInAt == Moved).Select(order => order.Key));
        Assert.Equal(["blocked-and-never-in", "renewal", "waiting"], orders.Where(order => order.LetInAt is null).Select(order => order.Key));
    }

    /// <summary>Orders of each kind with their companies, from before and after the 19th of December of 2026, when a company began to have a last day.</summary>
    private static Task BuyAsync(PlatformDbContext db)
    {
        var (old, recent) = (new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            WITH bought AS (
                SELECT gen_random_uuid() AS company, said.*
                FROM (VALUES ('open', 2, {recent}, NULL::date, false),
                             ('waiting', 1, {recent}, NULL, false),
                             ('blocked-and-never-in', 3, {recent}, NULL, false),
                             ('blocked-with-a-day', 3, {recent}, DATE '2027-01-19', false),
                             ('blocked-before-the-term', 3, {old}, NULL, false),
                             ('renewal', 2, {recent}, DATE '2027-01-19', true)) AS said (address, entry, bought_at, last_day, renews)),
            opened AS (
                INSERT INTO tenancy."Tenants" ("Id", "Key", "Name", "PrimaryColor", "SecondaryColor", "CreatedAt", "IsActive", "Plan", "AccessUntil")
                SELECT company, address, address, '#123456', '#654321', bought_at, entry = 2, 1, last_day FROM bought)
            INSERT INTO tenancy."SiteOrders" ("Id", "CreatedAt", "Status", "Plan", "People", "Value", "Cnpj", "Company", "Key", "Name", "Email", "Phone", "Method",
                "Entry", "EntryAt", "OpenedCompanyId", "RenewsCompanyId")
            SELECT gen_random_uuid(), bought_at, 0, 1, 50, 100, '11222333000181', address, address, 'Ana Lima', 'ana@aurora.test', '(11) 98888-7777', 1,
                entry, {Moved}, company, CASE WHEN renews THEN company END
            FROM bought
            """);
    }
}
