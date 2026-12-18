using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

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
                new CompanyAccessChange(First.AddDays(40), "2027-02-09→2027-03-31 · Pedido da Aurora · reabertura"),
                new CompanyAccessChange(First.AddDays(-5), "2026-12-31→2027-01-04 · reabertura"),
            ],
            Latest = [new CompanyAccessChange(First.AddDays(40), "2027-02-09→2027-03-31 · Pedido da Aurora · reabertura")],
        };

        var result = await Handle(history);

        Assert.Equal(
            [
                new CompanyRenewal(First.AddDays(40), CompanyRenewal.Operation, new DateOnly(2027, 3, 31)),
                new CompanyRenewal(First, CompanyRenewal.Site, new DateOnly(2027, 2, 9)),
                new CompanyRenewal(First.AddDays(-5), CompanyRenewal.Operation, new DateOnly(2027, 1, 4)),
            ],
            result.Value.Renewals);
        Assert.Equal(history.Latest, result.Value.Changes);
        Assert.Equal(["site", "reopenings:200", $"latest:{ListCompanyRenewals.LatestChanges}"], history.Asked);
    }

    [Fact]
    public async Task A_record_whose_new_day_cannot_be_read_still_counts_without_a_day()
    {
        var history = new History { Reopenings = [new CompanyAccessChange(First, "registro antigo · reabertura")] };

        var result = await Handle(history);

        Assert.Null(Assert.Single(result.Value.Renewals).Until);
    }

    private static Task<Result<CompanyRenewals>> Handle(History history) =>
        new ListCompanyRenewals(FakeCurrentActor.Operator, new FakeTenantContext(null), history)
            .HandleAsync(new ListCompanyRenewalsQuery(Aurora), CancellationToken.None);

    private sealed class History : ICompanyRenewalHistory
    {
        public IReadOnlyList<CompanyRenewal> Site { get; init; } = [];

        public IReadOnlyList<CompanyAccessChange> Reopenings { get; init; } = [];

        public IReadOnlyList<CompanyAccessChange> Latest { get; init; } = [];

        public List<string> Asked { get; } = [];

        public Task<IReadOnlyList<CompanyRenewal>> SiteRenewalsAsync(Guid companyId, CancellationToken cancellationToken)
        {
            Assert.Equal(Aurora, companyId);
            Asked.Add("site");
            return Task.FromResult(Site);
        }

        public Task<IReadOnlyList<CompanyAccessChange>> ChangesAsync(Guid companyId, bool reopeningsOnly, int take, CancellationToken cancellationToken)
        {
            Assert.Equal(Aurora, companyId);
            Asked.Add($"{(reopeningsOnly ? "reopenings" : "latest")}:{take}");
            return Task.FromResult(reopeningsOnly ? Reopenings : Latest);
        }
    }
}
