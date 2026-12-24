using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Domain.Finance;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>
/// The companies, the site's orders and the sales by hand as given, cut to the span as the database cuts them. What nobody paid
/// is handed over too, so the tests see who leaves it out.
/// </summary>
internal sealed class FakeFinanceQueries(IEnumerable<FinanceCompany> companies, FakeDirectSaleStore sales) : IFinanceQueries
{
    public List<FinanceCompany> Companies { get; } = [.. companies];

    public List<SiteOrder> Orders { get; } = [];

    /// <summary>Hands every sale over, whatever the span: the report as it was when it read them all.</summary>
    public bool ReadsEverything { get; set; }

    /// <summary>How many sales were handed over in all.</summary>
    public int Read { get; private set; }

    public Task<IReadOnlyList<FinanceCompany>> CompaniesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<FinanceCompany>>(Companies);

    public Task<FinanceCompany?> CompanyAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Companies.SingleOrDefault(company => company.Id == id));

    public Task<IReadOnlyList<DirectSale>> DirectSalesAsync(SalesSpan span, CancellationToken cancellationToken) =>
        Handed(sales.All.Where(sale => IsAsked(span, sale.Day, sale.Received, sale.CompanyId)));

    public Task<IReadOnlyList<SiteOrder>> SiteSalesAsync(SalesSpan span, CancellationToken cancellationToken) =>
        Handed(Orders.Where(order => IsAsked(span, DayOf(order), IsPaid(order), order.CompanyId)));

    public Task<IReadOnlyList<int>> YearsAsync(CancellationToken cancellationToken)
    {
        var demos = Companies.Where(company => company.IsDemo).Select(company => company.Id).ToHashSet();
        return Task.FromResult<IReadOnlyList<int>>([.. sales.All.Where(sale => !demos.Contains(sale.CompanyId)).Select(sale => sale.Day.Year)
            .Union(Orders.Where(order => (IsPaid(order) || order.IsOwed) && !(order.CompanyId is { } id && demos.Contains(id))).Select(order => DayOf(order).Year))]);
    }

    private bool IsAsked(SalesSpan span, DateOnly day, bool isReceived, Guid? companyId) =>
        ReadsEverything || !isReceived || (day >= span.From && day <= span.To) || (companyId is { } id && HasBoughtSince(span.Since, id));

    private bool HasBoughtSince(DateOnly day, Guid companyId) =>
        sales.All.Any(sale => sale.CompanyId == companyId && sale.Day >= day) ||
        Orders.Any(order => order.CompanyId == companyId && (order.IsOwed || (IsPaid(order) && DayOf(order) >= day)));

    private Task<IReadOnlyList<T>> Handed<T>(IEnumerable<T> chosen)
    {
        IReadOnlyList<T> handed = [.. chosen];
        Read += handed.Count;
        return Task.FromResult(handed);
    }

    private static bool IsPaid(SiteOrder order) => order.Payment == OrderPaymentStatus.Paid;

    private static DateOnly DayOf(SiteOrder order) => order.DueOn ?? Brasilia.DateOf(order.PaidAt ?? order.CreatedAt);
}
