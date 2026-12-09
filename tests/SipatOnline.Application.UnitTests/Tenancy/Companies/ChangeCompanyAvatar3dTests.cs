using SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ChangeCompanyAvatar3dTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_switches_the_3d_character(bool operatorInsideTheCompany)
    {
        var scene = CompanyScene.NotTheOperation(operatorInsideTheCompany);

        Refused.With(await Handle(scene, enabled: false), "tenant.avatar_3d.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task An_unknown_company_is_not_found()
    {
        var scene = CompanyScene.OperationWithoutCompanies();

        Refused.With(await Handle(scene, enabled: false), "tenant.avatar_3d.not_found", ErrorKind.NotFound);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Switching_on_what_is_on_changes_nothing_and_records_nothing()
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, enabled: true);

        Assert.True(result.Value);
        Assert.Empty(scene.Journal);
    }

    [Theory]
    [InlineData(false, "tenant.avatar_3d.disabled")]
    [InlineData(true, "tenant.avatar_3d.enabled")]
    public async Task A_switch_is_audited_before_it_is_saved(bool enabled, string action)
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { Avatar3dDisabled = enabled });

        var result = await Handle(scene, enabled);

        Assert.Equal(enabled, result.Value);
        Assert.Equal(!enabled, scene.Store.Row(CompanyScene.CompanyId).Avatar3dDisabled);
        Assert.Equal(new[] { "audit:" + action, "save" }, scene.Journal);
    }

    private static Task<Result<bool>> Handle(CompanyScene scene, bool enabled) =>
        new ChangeCompanyAvatar3d(scene.Actor, scene.TenantContext, scene.Store, scene.Audit, scene.Clock)
            .HandleAsync(new ChangeCompanyAvatar3dCommand(CompanyScene.CompanyId, enabled), CancellationToken.None);
}
