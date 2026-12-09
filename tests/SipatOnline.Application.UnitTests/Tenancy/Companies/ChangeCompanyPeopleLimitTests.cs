using SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ChangeCompanyPeopleLimitTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_changes_the_limit(bool operatorInsideTheCompany)
    {
        var scene = CompanyScene.NotTheOperation(operatorInsideTheCompany);

        var result = await Handle(scene, 80);

        Refused.With(result, "tenant.people_limit.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Refusals_come_in_order_forbidden_then_invalid_then_not_found()
    {
        // someone else, with a limit that is no limit, for a company there is not: still forbidden first
        Refused.With(await Handle(CompanyScene.NotTheOperation(operatorInsideTheCompany: false), 0), "tenant.people_limit.forbidden",
            ErrorKind.Forbidden);
        // the operation, with the same limit and no company: invalid before not found
        var empty = CompanyScene.OperationWithoutCompanies();
        Refused.With(await Handle(empty, 0), "tenant.people_limit.invalid", ErrorKind.Validation);
        Assert.False(empty.Store.Asked);
        Refused.With(await Handle(empty, 80), "tenant.people_limit.not_found", ErrorKind.NotFound);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(1_000_001)]
    public async Task A_limit_out_of_range_is_invalid(int maxPeople)
    {
        var scene = CompanyScene.Operation();

        Refused.With(await Handle(scene, maxPeople), "tenant.people_limit.invalid", ErrorKind.Validation);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task The_same_limit_changes_nothing_and_records_nothing()
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, 50);

        Assert.True(result.IsSuccess);
        Assert.Empty(scene.Journal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1_000_000)]
    [InlineData(null)]
    public async Task A_new_limit_or_none_is_audited_before_it_is_saved(int? maxPeople)
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, maxPeople);

        Assert.True(result.IsSuccess);
        Assert.Equal(CompanyScene.Company with { MaxPeople = maxPeople }, scene.Store.Row(CompanyScene.CompanyId));
        Assert.Equal(new[] { "audit:tenant.people_limit.changed", "save" }, scene.Journal);
    }

    private static Task<Result<bool>> Handle(CompanyScene scene, int? maxPeople) =>
        new ChangeCompanyPeopleLimit(scene.Actor, scene.TenantContext, scene.Store, scene.Audit, scene.Clock)
            .HandleAsync(new ChangeCompanyPeopleLimitCommand(CompanyScene.CompanyId, maxPeople), CancellationToken.None);
}
