using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ProvisionCompanyTests
{
    private readonly List<string> journal = [];
    private readonly FakeAuditTrail audit;

    public ProvisionCompanyTests() => audit = new FakeAuditTrail(journal);

    [Fact]
    public async Task Only_the_operation_creates_companies()
    {
        var result = await Handle(FakeCurrentActor.Administrator, Command());

        Refused.With(result, "tenant.provisioning.forbidden", ErrorKind.Forbidden);
        Assert.Equal("Você não tem permissão para cadastrar empresas.", result.Error.Message);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task An_operation_with_no_name_on_record_is_refused()
    {
        Refused.With(await Handle(FakeCurrentActor.NamelessOperator, Command()), "tenant.provisioning.actor_required", ErrorKind.Validation);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task A_key_the_company_cannot_have_is_refused_before_the_transaction()
    {
        Refused.With(await Handle(FakeCurrentActor.Operator, Command(key: "")), "tenant.key.required", ErrorKind.Validation);
        Assert.Empty(journal);
    }

    [Fact]
    public async Task A_key_in_use_is_a_conflict_and_nothing_is_committed()
    {
        var result = await Handle(FakeCurrentActor.Operator, Command(), keyRefusal: TenancyErrors.KeyDuplicate);

        Refused.With(result, "tenant.key.duplicate", ErrorKind.Conflict);
        Assert.Equal(new[] { "begin", "add" }, journal);
    }

    [Fact]
    public async Task An_administrator_the_platform_refuses_stops_the_creation_as_it_was_refused()
    {
        var refusal = new DomainError("identity.login_identifier.duplicate", "Já existe uma conta com esse login nesta empresa.", ErrorKind.Conflict);

        var result = await Handle(FakeCurrentActor.Operator, Command(), administratorRefusal: refusal);

        Assert.Same(refusal, result.Error);
        Assert.Equal(new[] { "begin", "add", "admin" }, journal);
    }

    [Fact]
    public async Task A_new_company_and_its_administrator_are_audited_before_the_commit()
    {
        var administrators = new FakeAdministrators(journal);

        var result = await Handle(FakeCurrentActor.Operator, Command(), administrators: administrators);

        var company = result.Value;
        Assert.Equal(("donima", "Dônima", CompanyScene.Now, true), (company.Key, company.Name, company.CreatedAt, company.IsActive));
        Assert.Equal(new[] { "begin", "add", "admin", "audit:tenant.provisioned", "commit" }, journal);
        Assert.Equal((new TenantId(company.Id), "donima-admin", "Admin Dônima", "AdminPassword123"), Assert.Single(administrators.Calls));
        var record = Assert.Single(audit.Records);
        Assert.Equal(("operator-1", new TenantId(company.Id), "tenant", company.Id.ToString("D"), CompanyScene.Now),
            (record.ActorId, record.TenantId, record.SubjectType, record.SubjectId, record.OccurredAt));
    }

    private Task<Result<TenantSummary>> Handle(FakeCurrentActor actor, ProvisionCompanyCommand command, DomainError? keyRefusal = null,
        DomainError? administratorRefusal = null, FakeAdministrators? administrators = null) =>
        new ProvisionCompany(actor,
                new SipatOnline.Tenancy.Application.Partners.NewAddress(new FakeTenantStore(journal) { Refusal = keyRefusal }, new FakeCompanySettingsStore(journal, []),
                    new FakePortalAddresses()),
                administrators ?? new FakeAdministrators(journal) { Refusal = administratorRefusal }, new AuditedChange(new FakeUnitOfWork(journal), audit),
                new AuditLines(actor, new FakeTenantContext(null), new FixedClock(CompanyScene.Now)), new FixedClock(CompanyScene.Now))
            .HandleAsync(command, CancellationToken.None);

    private static ProvisionCompanyCommand Command(string? key = "donima") =>
        new(key, "Dônima", "donima-admin", "Admin Dônima", "AdminPassword123");
}
