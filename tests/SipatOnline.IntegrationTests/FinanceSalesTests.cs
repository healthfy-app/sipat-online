using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace SipatOnline.IntegrationTests;

/// <summary>The sales the finance reads for a year, on a real database. Each one here carries, as the name of its buyer, whether it is read.</summary>
public sealed class FinanceSalesTests
{
    private const string Read = "lida";

    private const string LeftOut = "fica de fora";

    [DockerFact]
    public async Task A_year_reads_its_sales_the_year_before_what_is_owed_and_the_history_of_who_still_buys()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine").Build();
        await postgres.StartAsync();
        await using var db = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql(postgres.GetConnectionString(), npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName))
            .Options);
        await db.Database.MigrateAsync();
        var (buys, stopped, owes, demo) = (Company("compra"), Company("parou"), Company("deve"), Company("vitrine", isDemo: true));
        db.Tenants.AddRange(buys, stopped, owes, demo);
        db.DirectSales.AddRange(
            Sale(Read, buys, new(2022, 3, 1)), Sale(Read, buys, new(2026, 12, 20)),
            Sale(LeftOut, stopped, new(2022, 4, 1)), Sale(Read, stopped, new(2022, 5, 1), isReceived: false), Sale(Read, stopped, new(2023, 6, 1)),
            Sale(LeftOut, demo, new(2021, 1, 1)));
        db.SiteOrders.AddRange(
            Paid(Read, buys, At(2022, 7, 1, 15)), Paid(LeftOut, stopped, At(2022, 8, 1, 15)), Paid(LeftOut, null, At(2022, 9, 1, 15)),
            // the last hour of 2024 in Brasília, and the first of 2025
            Paid(Read, stopped, At(2025, 1, 1, 2)), Paid(LeftOut, stopped, At(2025, 1, 1, 3)),
            Paid(Read, null, At(2024, 2, 1, 15)), Paid(LeftOut, stopped, At(2024, 2, 1, 15), SiteOrderStatus.Refunded),
            Owed(Read, owes, new(2020, 9, 1)), Owed(LeftOut, null, new(2024, 9, 1)));
        await db.SaveChangesAsync();
        var finance = new EfFinanceQueries(db);
        var span = SalesSpan.Of(2024, today: new DateOnly(2027, 1, 10));

        var byHand = (await finance.DirectSalesAsync(span, CancellationToken.None)).Select(sale => sale.Company).ToList();
        var onTheSite = (await finance.SiteSalesAsync(span, CancellationToken.None)).Select(order => order.Buyer.Company).ToList();

        Assert.Equal([Read, Read, Read, Read], byHand);
        Assert.Equal([Read, Read, Read, Read], onTheSite);
        Assert.Equal([2020, 2022, 2023, 2024, 2025, 2026], (await finance.YearsAsync(CancellationToken.None)).Order());
    }

    private static DateTimeOffset At(int year, int month, int day, int hour) => new(year, month, day, hour, 0, 0, TimeSpan.Zero);

    private static TenantEntity Company(string key, bool isDemo = false) => new()
    {
        Id = Guid.NewGuid(),
        Key = key,
        Name = key,
        PrimaryColor = "#123456",
        SecondaryColor = "#654321",
        CreatedAt = At(2020, 1, 1, 12),
        IsActive = true,
        IsDemo = isDemo,
    };

    private static DirectSaleEntity Sale(string name, TenantEntity company, DateOnly day, bool isReceived = true) => new()
    {
        Id = Guid.NewGuid(),
        CompanyId = company.Id,
        Company = name,
        Value = 100m,
        People = 50,
        Day = day,
        Received = isReceived,
        CreatedAt = At(2020, 1, 1, 12),
    };

    private static SiteOrderEntity Paid(string name, TenantEntity? company, DateTimeOffset at, SiteOrderStatus status = SiteOrderStatus.Active) =>
        Order(name, company, status, at);

    /// <summary>One whose company came in before paying, if there is a company yet.</summary>
    private static SiteOrderEntity Owed(string name, TenantEntity? company, DateOnly dueOn)
    {
        var order = Order(name, company, SiteOrderStatus.Pending, paidAt: null);
        (order.ChargeId, order.BoletoLine, order.BoletoDueOn, order.Entry) = ("cobranca", "linha", dueOn, (int)EntryStatus.Allowed);
        return order;
    }

    private static SiteOrderEntity Order(string name, TenantEntity? company, SiteOrderStatus status, DateTimeOffset? paidAt) => new()
    {
        Id = Guid.NewGuid(),
        CreatedAt = At(2020, 1, 1, 12),
        Status = (int)status,
        People = 50,
        Value = 100m,
        Cnpj = "98765432000198",
        Company = name,
        Key = "portal",
        Name = "Quem Comprou",
        Email = "compras@example.com",
        Phone = "11999990000",
        PaidAt = paidAt,
        OpenedCompanyId = company?.Id,
    };
}
