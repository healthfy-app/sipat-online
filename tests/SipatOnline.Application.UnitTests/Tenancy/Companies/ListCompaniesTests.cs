using SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ListCompaniesTests
{
    [Fact]
    public async Task Only_the_operation_lists_companies()
    {
        var result = await new ListCompanies(FakeCurrentActor.Administrator, new FakeTenantStore([]))
            .HandleAsync(new ListCompaniesQuery(), CancellationToken.None);

        Refused.With(result, "tenant.provisioning.forbidden", ErrorKind.Forbidden);
        Assert.Equal("Você não tem permissão para consultar as empresas.", result.Error.Message);
    }

    [Fact]
    public async Task The_operation_sees_every_company_as_a_summary()
    {
        var donima = Tenant.Create("donima", "Dônima", CompanyScene.Now).Value;
        var triwatt = Tenant.Create("triwatt", "Triwatt", CompanyScene.Now.AddDays(1)).Value;

        var result = await new ListCompanies(FakeCurrentActor.Operator, new FakeTenantStore([], donima, triwatt))
            .HandleAsync(new ListCompaniesQuery(), CancellationToken.None);

        Assert.Equal(new[]
        {
            new TenantSummary(donima.Id.Value, "donima", "Dônima", CompanyScene.Now, true),
            new TenantSummary(triwatt.Id.Value, "triwatt", "Triwatt", CompanyScene.Now.AddDays(1), true),
        }, result.Value);
    }
}
