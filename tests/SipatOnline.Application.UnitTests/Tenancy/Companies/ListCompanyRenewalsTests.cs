using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ListCompanyRenewalsTests
{
    private static readonly Guid Aurora = Guid.Parse("0b6f9c3e-2a41-4d8e-9f17-3c5a7e2b1d40");
    private static readonly DateTimeOffset First = new(2027, 1, 10, 13, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_reads_the_renewals(bool operatorInsideTheCompany)
    {
        var history = new History();
        var asking = operatorInsideTheCompany ? (FakeCurrentActor.Operator, Aurora) : (FakeCurrentActor.Administrator, (Guid?)null);

        var result = await new ListCompanyRenewals(asking.Item1, new FakeTenantContext(asking.Item2), history)
            .HandleAsync(new ListCompanyRenewalsQuery(Aurora), CancellationToken.None);

        Refused.With(result, "tenant.access.forbidden", ErrorKind.Forbidden);
        Assert.Empty(history.Asked);
    }

    [Fact]
    public async Task The_site_renewals_and_the_operation_reopenings_come_together_newest_first()
    {
        var history = new History
        {
            Site = [new CompanyRenewal(First, CompanyRenewal.Site, new DateOnly(2027, 2, 9))],
            Reopenings =
            [
                Reopening(First.AddDays(40), new DateOnly(2027, 2, 9), new DateOnly(2027, 3, 31), "Pedido da Aurora"),
                Reopening(First.AddDays(-5), new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 4)),
            ],
            Latest =
            [
                Reopening(First.AddDays(40), new DateOnly(2027, 2, 9), new DateOnly(2027, 3, 31), "Pedido da Aurora"),
                new AccessChange(Aurora, new DateOnly(2027, 2, 9), null, First.AddDays(30), "operator-1", AccessOrigin.Operation),
                new AccessChange(Aurora, null, new DateOnly(2027, 2, 9), First, "site", AccessOrigin.Purchase),
            ],
        };

        var result = await Handle(history);

        Assert.Equal(
            [
                new CompanyRenewal(First.AddDays(40), CompanyRenewal.Operation, new DateOnly(2027, 3, 31)),
                new CompanyRenewal(First, CompanyRenewal.Site, new DateOnly(2027, 2, 9)),
                new CompanyRenewal(First.AddDays(-5), CompanyRenewal.Operation, new DateOnly(2027, 1, 4)),
            ],
            result.Value.Renewals);
        // where each one came from, in the words the audit always had
        Assert.Equal(
            [
                new CompanyAccessChange(First.AddDays(40), new DateOnly(2027, 2, 9), new DateOnly(2027, 3, 31), "Pedido da Aurora · reabertura"),
                new CompanyAccessChange(First.AddDays(30), new DateOnly(2027, 2, 9), null, ""),
                new CompanyAccessChange(First, null, new DateOnly(2027, 2, 9), "compra"),
            ],
            result.Value.Changes);
        Assert.Equal(["site", "reopenings:200", $"latest:{ListCompanyRenewals.LatestChanges}"], history.Asked);
    }

    private static AccessChange Reopening(DateTimeOffset at, DateOnly before, DateOnly after, string? reason = null) =>
        new(Aurora, before, after, at, "operator-1", AccessOrigin.Operation, reason, IsReopening: true);

    private static Task<Result<CompanyRenewals>> Handle(History history) =>
        new ListCompanyRenewals(FakeCurrentActor.Operator, new FakeTenantContext(null), history)
            .HandleAsync(new ListCompanyRenewalsQuery(Aurora), CancellationToken.None);

    private sealed class History : ICompanyRenewalHistory
    {
        public IReadOnlyList<CompanyRenewal> Site { get; init; } = [];

        public IReadOnlyList<AccessChange> Reopenings { get; init; } = [];

        public IReadOnlyList<AccessChange> Latest { get; init; } = [];

        public List<string> Asked { get; } = [];

        public Task AddAsync(AccessChange change, CancellationToken cancellationToken) => throw new InvalidOperationException("Reading writes nothing.");

        public Task<IReadOnlyList<CompanyRenewal>> SiteRenewalsAsync(Guid companyId, CancellationToken cancellationToken)
        {
            Assert.Equal(Aurora, companyId);
            Asked.Add("site");
            return Task.FromResult(Site);
        }

        public Task<IReadOnlyList<AccessChange>> ChangesAsync(Guid companyId, bool reopeningsOnly, int take, CancellationToken cancellationToken)
        {
            Assert.Equal(Aurora, companyId);
            Asked.Add($"{(reopeningsOnly ? "reopenings" : "latest")}:{take}");
            return Task.FromResult(reopeningsOnly ? Reopenings : Latest);
        }
    }
}
