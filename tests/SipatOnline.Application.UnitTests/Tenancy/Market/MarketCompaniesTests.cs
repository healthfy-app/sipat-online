using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Market;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Application.UnitTests.Tenancy.Market;

/// <summary>What the operation does to the companies of its map leaves a line in the history, in the transaction of the change.</summary>
public sealed class MarketCompaniesTests
{
    private const int City = 3550308;
    private const int OtherCity = 3509502;

    private readonly CompanyScene scene = CompanyScene.OperationWithoutCompanies();

    [Fact]
    public async Task A_list_comes_in_whole_with_one_line_that_says_what_it_brought()
    {
        var store = new FakeMarketCompanyStore(scene.Journal, Company("Metalúrgica Alfa", City));

        var brought = await Bring(store, Ask("METALÚRGICA ALFA", City, employees: 40), Ask("Metalúrgica Alfa", OtherCity), Ask("Tecelagem Beta", City), Ask("tecelagem beta", City));

        Assert.Equal(new MarketCompaniesAdded(2, 2, 1), brought.Value);
        Assert.Equal(["begin", "add:2", "complete:2", "audit:market.companies.registered", "commit"], scene.Journal);
        Assert.Equal("incluídas: 2, já estavam: 2, completadas: 1", Assert.Single(scene.Audit.Records).Detail);
    }

    [Fact]
    public async Task The_same_list_sent_again_leaves_no_line()
    {
        var store = new FakeMarketCompanyStore(scene.Journal, Company("Metalúrgica Alfa", City));

        Assert.Equal(new MarketCompaniesAdded(0, 1, 0), (await Bring(store, Ask("Metalúrgica Alfa", City))).Value);
        Assert.Empty(scene.Audit.Records);
    }

    [Fact]
    public async Task The_people_and_the_removal_are_recorded_with_the_name_of_the_company()
    {
        var company = Company("Metalúrgica Alfa", City);
        var store = new FakeMarketCompanyStore(scene.Journal, company);

        Assert.True((await new ChangeMarketEmployees(scene.Operator, store).HandleAsync(new ChangeMarketEmployeesCommand(company.Id, 120), CancellationToken.None)).IsSuccess);
        Assert.Equal(MarketCompanySize.Medium, Assert.Single(store.Kept).Size);
        Assert.True((await Remove(store, company.Id)).IsSuccess);

        Assert.Equal(["Metalúrgica Alfa · sem número→120", "Metalúrgica Alfa"], scene.Audit.Records.Select(record => record.Detail));
        Refused.With(await Remove(store, company.Id), "market.not_found", ErrorKind.NotFound);
    }

    [Theory]
    [InlineData(0, int.MaxValue, false, new[] { MarketCompanySize.Small, MarketCompanySize.Medium })]
    [InlineData(99, 100, false, new[] { MarketCompanySize.Small, MarketCompanySize.Medium })]
    [InlineData(100, 200, true, new[] { MarketCompanySize.Medium, MarketCompanySize.Unknown })]
    [InlineData(500, 900, false, new MarketCompanySize[0])]
    public void A_company_that_says_only_its_size_is_let_through_when_its_people_meet_the_range(int from, int to, bool unknown, MarketCompanySize[] sizes) =>
        Assert.Equal(sizes, MarketCompanyRules.SizesWithin(from, to, unknown));

    [Theory]
    [InlineData(null, MarketCompanySize.Unknown)]
    [InlineData(19, MarketCompanySize.Unknown)]
    [InlineData(20, MarketCompanySize.Small)]
    [InlineData(99, MarketCompanySize.Small)]
    [InlineData(100, MarketCompanySize.Medium)]
    [InlineData(499, MarketCompanySize.Medium)]
    [InlineData(500, MarketCompanySize.Unknown)]
    public void The_size_goes_with_the_people(int? employees, MarketCompanySize size) => Assert.Equal(size, MarketCompanyRules.SizeOf(employees));

    [Fact]
    public void An_address_that_does_not_fit_is_told_how_long_it_may_be()
    {
        var typed = new MarketCompanyDraft("Metalúrgica Alfa", City, "small", null, "Lista pública", null, null, new string('a', PlaceText.AddressLength + 1));

        Assert.Equal("O contato tem até 200 letras, o endereço, até 300, e a observação, até 500.", MarketCompanyRules.Check(typed, CompanyScene.Now).Error.Message);
    }

    private Task<Result<MarketCompaniesAdded>> Bring(FakeMarketCompanyStore store, params RegisterMarketCompanyCommand[] companies) =>
        new RegisterMarketCompanies(scene.Operator, store, scene.Clock).HandleAsync(new RegisterMarketCompaniesCommand(companies), CancellationToken.None);

    private Task<Result<Done>> Remove(FakeMarketCompanyStore store, Guid id) =>
        new RemoveMarketCompany(scene.Operator, store).HandleAsync(new RemoveMarketCompanyCommand(id), CancellationToken.None);

    private static MarketCompany Company(string name, int city) =>
        new(Guid.CreateVersion7(), CompanyScene.Now, name, city, MarketCompanySize.Unknown, null, "Lista pública", null, null);

    private static RegisterMarketCompanyCommand Ask(string name, int city, int? employees = null) =>
        new(name, city, "unknown", null, "Lista pública", null, null, null, new MarketFigures(Employees: employees));
}
