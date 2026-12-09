using SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ChangeCompanyPlanTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_changes_a_plan(bool operatorInsideTheCompany)
    {
        var scene = CompanyScene.NotTheOperation(operatorInsideTheCompany);

        var result = await Handle(scene, "Ouro");

        Refused.With(result, "tenant.plan.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_name_that_is_no_plan_is_refused_before_anything_else()
    {
        var scene = CompanyScene.NotTheOperation(operatorInsideTheCompany: false);

        var result = await Handle(scene, "Platina");

        Refused.With(result, "tenant.plan.invalid", ErrorKind.Validation);
        Assert.Equal("Escolha um plano válido: Bronze, Prata, Ouro ou Diamante.", result.Error.Message);
        Assert.False(scene.Store.Asked);
    }

    [Fact]
    public async Task An_unknown_company_is_not_found()
    {
        var scene = CompanyScene.OperationWithoutCompanies();

        var result = await Handle(scene, "Ouro");

        Refused.With(result, "tenant.plan.not_found", ErrorKind.NotFound);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_new_plan_is_audited_before_it_is_saved()
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, "ouro");

        Assert.Equal(CompanyPlan.Ouro, result.Value);
        Assert.Equal(CompanyScene.Company with { Plan = CompanyPlan.Ouro }, scene.Store.Row(CompanyScene.CompanyId));
        Assert.Equal(new[] { "audit:tenant.plan.changed", "save" }, scene.Journal);
        var record = Assert.Single(scene.Audit.Records);
        Assert.Equal(("operator-1", new TenantId(CompanyScene.CompanyId), "tenant", CompanyScene.CompanyId.ToString("D"), CompanyScene.Now),
            (record.ActorId, record.TenantId, record.SubjectType, record.SubjectId, record.OccurredAt));
    }

    [Fact]
    public async Task The_same_plan_is_still_audited_because_a_new_company_counts_on_it()
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, "Prata");

        Assert.Equal(CompanyPlan.Prata, result.Value);
        Assert.Equal(new[] { "audit:tenant.plan.changed", "save" }, scene.Journal);
    }

    private static Task<Result<CompanyPlan>> Handle(CompanyScene scene, string? plan) =>
        new ChangeCompanyPlan(scene.Actor, scene.TenantContext, scene.Store, scene.Audit, scene.Clock)
            .HandleAsync(new ChangeCompanyPlanCommand(CompanyScene.CompanyId, plan), CancellationToken.None);
}
