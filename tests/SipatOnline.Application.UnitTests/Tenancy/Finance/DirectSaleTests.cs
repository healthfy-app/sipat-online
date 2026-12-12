using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Application.UnitTests.Tenancy.Finance;

public sealed class DirectSaleTests
{
    private static readonly DirectSaleTerms Good = new(1_250.50m, 120, new DateOnly(2026, 12, 5), Received: true, "  Fechada por telefone  ");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_writes_corrects_and_removes_a_sale(bool operatorInsideTheCompany)
    {
        var scene = FinanceScene.NotTheOperation(operatorInsideTheCompany);
        var sale = scene.Sold(FinanceScene.Aurora, "2026-12-01", 900, 80);

        Refused.With(await Register(scene, FinanceScene.Aurora.Id, Good), "finance.forbidden", ErrorKind.Forbidden);
        Refused.With(await Change(scene, sale.Id, Good), "finance.forbidden", ErrorKind.Forbidden);
        Refused.With(await Remove(scene, sale.Id), "finance.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
        Assert.Equal(sale, scene.Sales.Only);
    }

    [Theory]
    [InlineData(0d, 120, "2026-12-05", true, 0, "finance.sale.value.invalid")]
    [InlineData(-10d, 120, "2026-12-05", true, 0, "finance.sale.value.invalid")]
    [InlineData(10.001, 120, "2026-12-05", true, 0, "finance.sale.value.invalid")]
    [InlineData(10_000_000d, 120, "2026-12-05", true, 0, "finance.sale.value.invalid")]
    [InlineData(500d, 0, "2026-12-05", true, 0, "finance.sale.people.invalid")]
    [InlineData(500d, 1_000_001, "2026-12-05", true, 0, "finance.sale.people.invalid")]
    [InlineData(500d, 120, "2019-12-31", true, 0, "finance.sale.day.invalid")]
    [InlineData(500d, 120, "2031-12-13", false, 0, "finance.sale.day.invalid")]
    [InlineData(500d, 120, "2026-12-13", true, 0, "finance.sale.received.ahead")]
    [InlineData(500d, 120, "2026-12-05", true, 301, "finance.sale.note.too_long")]
    public async Task Terms_out_of_range_are_refused_for_a_new_sale_and_for_a_change(double value, int people, string day, bool received, int note,
        string code)
    {
        var scene = FinanceScene.Operation();
        var sale = scene.Sold(FinanceScene.Aurora, "2026-12-01", 900, 80);
        var terms = new DirectSaleTerms((decimal)value, people, DateOnly.Parse(day), received, note == 0 ? null : new string('a', note));

        Refused.With(await Register(scene, FinanceScene.Aurora.Id, terms), code, ErrorKind.Validation);
        Refused.With(await Change(scene, sale.Id, terms), code, ErrorKind.Validation);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_sale_for_a_company_there_is_not_is_refused_after_its_terms()
    {
        var scene = FinanceScene.Operation();

        Refused.With(await Register(scene, Guid.NewGuid(), Good with { People = 0 }), "finance.sale.people.invalid", ErrorKind.Validation);
        Refused.With(await Register(scene, Guid.NewGuid(), Good), "finance.company.not_found", ErrorKind.NotFound);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_new_sale_keeps_the_company_s_name_and_is_audited_before_it_is_kept()
    {
        var scene = FinanceScene.Operation();

        var result = await Register(scene, FinanceScene.Boreal.Id, Good);

        Assert.True(result.IsSuccess);
        Assert.Equal(new DirectSale(result.Value, FinanceScene.Boreal.Id, "Boreal", 1_250.50m, 120, new DateOnly(2026, 12, 5), true,
            "Fechada por telefone", FinanceScene.Now), scene.Sales.Only);
        Assert.Equal(new[] { "audit:finance.sale.registered", "add" }, scene.Journal);
        var record = Assert.Single(scene.Audit.Records);
        Assert.Equal(("operator-1", null, "direct_sale", result.Value.ToString("D")), (record.ActorId, record.TenantId, record.SubjectType, record.SubjectId));
    }

    [Fact]
    public async Task A_sale_still_to_come_in_may_be_due_ahead_and_one_that_came_in_may_be_of_today()
    {
        var scene = FinanceScene.Operation();

        Assert.True((await Register(scene, FinanceScene.Aurora.Id, Good with { Day = new DateOnly(2027, 1, 20), Received = false, Note = " " })).IsSuccess);
        Assert.True((await Register(scene, FinanceScene.Aurora.Id, Good with { Day = FinanceScene.Today })).IsSuccess);
        Assert.Equal(2, scene.Sales.Count);
    }

    [Fact]
    public async Task A_correction_changes_the_terms_and_never_the_company()
    {
        var scene = FinanceScene.Operation();
        var sale = scene.Sold(FinanceScene.Aurora, "2026-12-01", 900, 80, received: false, note: "A combinar");

        var result = await Change(scene, sale.Id, Good);

        Assert.True(result.IsSuccess);
        Assert.Equal(sale with { Value = 1_250.50m, People = 120, Day = new DateOnly(2026, 12, 5), Received = true, Note = "Fechada por telefone" },
            scene.Sales.Only);
        Assert.Equal(new[] { "audit:finance.sale.changed", "save" }, scene.Journal);
    }

    [Fact]
    public async Task The_same_terms_change_nothing_and_record_nothing()
    {
        var scene = FinanceScene.Operation();
        var sale = scene.Sold(FinanceScene.Aurora, "2026-12-01", 900, 80, note: "A combinar");

        var result = await Change(scene, sale.Id, new DirectSaleTerms(900, 80, new DateOnly(2026, 12, 1), true, " A combinar "));

        Assert.True(result.IsSuccess);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_sale_is_removed_once_with_the_record_of_who_did_it()
    {
        var scene = FinanceScene.Operation();
        var sale = scene.Sold(FinanceScene.Aurora, "2026-12-01", 900, 80);

        Assert.True((await Remove(scene, sale.Id)).IsSuccess);

        Assert.Equal(0, scene.Sales.Count);
        Assert.Equal(new[] { "audit:finance.sale.removed", "remove" }, scene.Journal);
        Refused.With(await Remove(scene, sale.Id), "finance.sale.not_found", ErrorKind.NotFound);
        Refused.With(await Change(scene, sale.Id, Good), "finance.sale.not_found", ErrorKind.NotFound);
    }

    private static Task<Result<Guid>> Register(FinanceScene scene, Guid companyId, DirectSaleTerms terms) =>
        new RegisterDirectSale(scene.Actor, scene.TenantContext, scene.Sales, scene.Finance, scene.Audit, scene.Clock)
            .HandleAsync(new RegisterDirectSaleCommand(companyId, terms), CancellationToken.None);

    private static Task<Result<bool>> Change(FinanceScene scene, Guid id, DirectSaleTerms terms) =>
        new ChangeDirectSale(scene.Actor, scene.TenantContext, scene.Sales, scene.Audit, scene.Clock)
            .HandleAsync(new ChangeDirectSaleCommand(id, terms), CancellationToken.None);

    private static Task<Result<bool>> Remove(FinanceScene scene, Guid id) =>
        new RemoveDirectSale(scene.Actor, scene.TenantContext, scene.Sales, scene.Audit, scene.Clock)
            .HandleAsync(new RemoveDirectSaleCommand(id), CancellationToken.None);
}
