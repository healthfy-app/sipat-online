using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ChangeCompanyAccessTests
{
    private static readonly DateOnly Last = new(2027, 2, 14);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_changes_the_last_day(bool operatorInsideTheCompany)
    {
        var scene = CompanyScene.NotTheOperation(operatorInsideTheCompany);

        Refused.With(await Handle(scene, Last), "tenant.access.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Saves_the_date_with_its_record_under_the_operator()
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { AccessUntil = new DateOnly(2027, 1, 15) });

        var result = await Handle(scene, Last, "Renovação de Aurora");

        Assert.Equal(Last, result.Value.AccessUntil);
        Assert.Equal(Last, scene.Store.Row(CompanyScene.CompanyId).AccessUntil);
        Assert.Equal(new[] { "begin", "save", "audit:tenant.access_until", "commit" }, scene.Journal);
        var record = Assert.Single(scene.Audit.Records);
        Assert.Equal(("operator-1", "tenant", CompanyScene.CompanyId.ToString("D")), (record.ActorId, record.SubjectType, record.SubjectId));
        Assert.Equal("2027-01-15→2027-02-14 · Renovação de Aurora", record.Detail);
        Assert.Equal(new AccessChange(CompanyScene.CompanyId, new DateOnly(2027, 1, 15), Last, CompanyScene.Now, "operator-1", AccessOrigin.Operation,
            "Renovação de Aurora"), Assert.Single(scene.History.Changes));
    }

    [Fact]
    public async Task Clears_the_date()
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { AccessUntil = Last });

        var result = await Handle(scene, null);

        Assert.Null(result.Value.AccessUntil);
        Assert.Null(scene.Store.Row(CompanyScene.CompanyId).AccessUntil);
        Assert.Equal(new[] { "begin", "save", "audit:tenant.access_until", "commit" }, scene.Journal);
        Assert.Equal("2027-02-14→sem prazo", Assert.Single(scene.Audit.Records).Detail);
    }

    [Theory]
    [InlineData("2026-12-08", "2027-01-08", "Pedido da Aurora", "2026-12-08→2027-01-08 · Pedido da Aurora · reabertura")]
    [InlineData("2026-11-20", "2026-12-09", null, "2026-11-20→2026-12-09 · reabertura")]
    public async Task A_closed_company_given_today_or_later_is_recorded_as_reopened(string old, string changed, string? reason, string detail)
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { AccessUntil = Day(old) });

        await Handle(scene, Day(changed), reason);

        Assert.Equal(detail, Assert.Single(scene.Audit.Records).Detail);
        Assert.True(Assert.Single(scene.History.Changes).IsReopening);
    }

    [Theory]
    [InlineData("2026-12-08", "2026-12-01")]
    [InlineData("2026-12-08", null)]
    [InlineData("2026-12-09", "2027-01-08")]
    [InlineData(null, "2027-01-08")]
    public async Task Only_a_closed_company_brought_back_open_is_a_reopening(string? old, string? changed)
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { AccessUntil = Day(old) });

        await Handle(scene, Day(changed));

        Assert.DoesNotContain("reabertura", Assert.Single(scene.Audit.Records).Detail, StringComparison.Ordinal);
        Assert.False(Assert.Single(scene.History.Changes).IsReopening);
    }

    [Theory]
    [InlineData("2027-01-15", "Pedido da Aurora · reabertura", "2027-01-15→2027-02-14 · Pedido da Aurora")]
    [InlineData("2027-01-15", "  Reabertura ", "2027-01-15→2027-02-14")]
    [InlineData("2026-12-08", "Pedido · reabertura · reabertura", "2026-12-08→2027-02-14 · Pedido · reabertura")]
    public async Task A_typed_reabertura_at_the_end_of_the_reason_never_makes_the_mark(string old, string reason, string detail)
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { AccessUntil = Day(old) });

        await Handle(scene, Last, reason);

        Assert.Equal(detail, Assert.Single(scene.Audit.Records).Detail);
    }

    [Fact]
    public async Task The_same_date_changes_nothing_and_records_nothing()
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { AccessUntil = Last });

        var result = await Handle(scene, Last);

        Assert.Equal(Last, result.Value.AccessUntil);
        Assert.Empty(scene.Journal);
        Assert.Empty(scene.History.Changes);
    }

    [Fact]
    public async Task Reason_longer_than_200_is_refused()
    {
        var scene = CompanyScene.Operation();

        Refused.With(await Handle(scene, Last, new string('a', 201)), "tenant.access.reason_too_long", ErrorKind.Validation);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task A_reason_of_200_after_trimming_is_accepted()
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, Last, "  " + new string('a', 200) + "  ");

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Unknown_company_is_not_found()
    {
        var scene = CompanyScene.OperationWithoutCompanies();

        Refused.With(await Handle(scene, Last), "tenant.access.not_found", ErrorKind.NotFound);
        Assert.Empty(scene.Journal);
    }

    private static DateOnly? Day(string? text) => text is null ? null : DateOnly.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    private static Task<Result<CompanySettings>> Handle(CompanyScene scene, DateOnly? accessUntil, string? reason = null) =>
        new ChangeCompanyAccess(scene.Operator, scene.Store, scene.Dates)
            .HandleAsync(new ChangeCompanyAccessCommand(CompanyScene.CompanyId, accessUntil, reason), CancellationToken.None);
}
