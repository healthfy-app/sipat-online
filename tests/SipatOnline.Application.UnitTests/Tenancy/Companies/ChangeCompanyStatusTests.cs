using SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ChangeCompanyStatusTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_turns_a_company_off_or_on(bool operatorInsideTheCompany)
    {
        var scene = CompanyScene.NotTheOperation(operatorInsideTheCompany);

        Refused.With(await Handle(scene, isActive: false), "tenant.status.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task An_unknown_company_is_not_found()
    {
        var scene = CompanyScene.OperationWithoutCompanies();

        Refused.With(await Handle(scene, isActive: false), "tenant.status.not_found", ErrorKind.NotFound);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Turning_on_a_company_that_is_on_changes_nothing_and_records_nothing()
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, isActive: true);

        Assert.True(result.Value);
        Assert.Empty(scene.Journal);
    }

    [Theory]
    [InlineData(false, "tenant.deactivated")]
    [InlineData(true, "tenant.reactivated")]
    public async Task A_new_status_is_audited_before_it_is_saved_and_comes_back_as_asked(bool isActive, string action)
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { IsActive = !isActive });

        var result = await Handle(scene, isActive);

        Assert.Equal(isActive, result.Value);
        Assert.Equal(isActive, scene.Store.Row(CompanyScene.CompanyId).IsActive);
        Assert.Equal(new[] { "audit:" + action, "save" }, scene.Journal);
    }

    private static Task<Result<bool>> Handle(CompanyScene scene, bool isActive) =>
        new ChangeCompanyStatus(scene.Actor, scene.TenantContext, scene.Store, scene.Audit, scene.Clock)
            .HandleAsync(new ChangeCompanyStatusCommand(CompanyScene.CompanyId, isActive), CancellationToken.None);
}
