using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class CreateCompanyTests
{
    private static readonly TenantSummary Created = new(CompanyScene.CompanyId, "donima", "Dônima", CompanyScene.Now, true);

    private readonly List<string> journal = [];
    private readonly RecordingUseCase<ProvisionCompanyCommand, TenantSummary> provision;
    private readonly RecordingUseCase<ChangeCompanyPlanCommand, CompanyPlan> plan;
    private readonly RecordingUseCase<ChangeCompanyPeopleLimitCommand, bool> limit;
    private readonly RecordingUseCase<ChangeCompanyAccessCommand, CompanySettings> access;
    private Result<TenantSummary> provisioned = Result<TenantSummary>.Success(Created);

    public CreateCompanyTests()
    {
        provision = new("provision", journal, _ => provisioned);
        plan = new("plan", journal, _ => Result<CompanyPlan>.Success(CompanyPlan.Bronze));
        limit = new("limit", journal, _ => Result<bool>.Success(true));
        access = new("access", journal, _ => Result<CompanySettings>.Success(CompanyScene.Company));
    }

    [Theory]
    [InlineData("Platina", null, "tenant.plan.invalid")]
    [InlineData("", null, "tenant.plan.invalid")]
    [InlineData(null, 0, "tenant.people_limit.invalid")]
    [InlineData("Ouro", 1_000_001, "tenant.people_limit.invalid")]
    public async Task A_bad_plan_or_limit_stops_before_the_company_exists(string? planName, int? maxPeople, string code)
    {
        Refused.With(await Handle(Request(planName, maxPeople)), code, ErrorKind.Validation);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task A_refused_company_comes_back_as_it_was_refused_and_nothing_follows()
    {
        var refusal = new DomainError("tenant.key.duplicate", "Já existe uma empresa com esse identificador.", ErrorKind.Conflict);
        provisioned = Result<TenantSummary>.Failure(refusal);

        var result = await Handle(Request("Ouro", 50));

        Assert.Same(refusal, result.Error);
        Assert.Equal(new[] { "provision" }, journal);
    }

    [Fact]
    public async Task The_company_is_provisioned_with_what_was_asked()
    {
        await Handle(Request());

        Assert.Equal(new ProvisionCompanyCommand("donima", "Dônima", "donima-admin", "Admin Dônima", "AdminPassword123"),
            Assert.Single(provision.Calls));
    }

    [Fact]
    public async Task Without_a_plan_the_company_starts_on_Bronze_and_without_a_limit_none_is_set()
    {
        var result = await Handle(Request());

        Assert.Equal(Created, result.Value);
        Assert.Equal(new[] { "provision", "plan" }, journal);
        Assert.Equal(new ChangeCompanyPlanCommand(CompanyScene.CompanyId, "Bronze"), Assert.Single(plan.Calls));
    }

    [Fact]
    public async Task The_plan_and_the_limit_asked_for_follow_the_company_in_order()
    {
        var result = await Handle(Request("Ouro", 50));

        Assert.Equal(Created, result.Value);
        Assert.Equal(new[] { "provision", "plan", "limit" }, journal);
        Assert.Equal(new ChangeCompanyPlanCommand(CompanyScene.CompanyId, "Ouro"), Assert.Single(plan.Calls));
        Assert.Equal(new ChangeCompanyPeopleLimitCommand(CompanyScene.CompanyId, 50), Assert.Single(limit.Calls));
    }

    [Fact]
    public async Task CreateCompany_keeps_the_date_it_was_given()
    {
        var last = new DateOnly(2027, 1, 15);

        await Handle(Request() with { AccessUntil = last });

        Assert.Equal(new[] { "provision", "plan", "access" }, journal);
        Assert.Equal(new ChangeCompanyAccessCommand(CompanyScene.CompanyId, last, null), Assert.Single(access.Calls));
    }

    [Fact]
    public async Task CreateCompany_without_date_has_no_term()
    {
        await Handle(Request());

        Assert.Empty(access.Calls);
    }

    private Task<Result<TenantSummary>> Handle(CreateTenantRequest request) =>
        new CreateCompany(provision, plan, limit, access, new FakeUnitOfWork([])).HandleAsync(request, CancellationToken.None);

    private static CreateTenantRequest Request(string? planName = null, int? maxPeople = null) =>
        new("donima", "Dônima", "donima-admin", "Admin Dônima", "AdminPassword123", planName, maxPeople);
}
