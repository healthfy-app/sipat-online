using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Partners.Managers;
using SipatOnline.Tenancy.Application.Partners.Trainings;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Partners;

/// <summary>The people behind the numbers of the partners.</summary>
public sealed class PartnerListsTests
{
    private static readonly PartnerApplicant Partner = new("revenda", "Revenda Sul", null, null, true, false, "Gisele Prado", "gisele");

    [Fact]
    public async Task Only_the_operation_reads_who_manages_a_partner_and_only_a_partner_has_managers()
    {
        Assert.Equal([new PartnerManagerContact("Gisele Prado", Partner.ManagerEmail, Partner.ManagerEmail)], (await Read(FakeCurrentActor.Operator, Partner)).Value);
        Assert.Equal(PartnerErrors.PartnerNotFound, (await Read(FakeCurrentActor.Operator, partner: null)).Error);
        Assert.Equal(PartnerErrors.Forbidden, (await Read(new FakeCurrentActor(PlatformRoles.ClientAdmin, null), Partner)).Error);

        static Task<Result<IReadOnlyList<PartnerManagerContact>>> Read(ICurrentActor actor, PartnerApplicant? partner) =>
            new ListPartnerManagers(actor, new FakeTenantContext(null), new FakePartnerQueries(partner)).HandleAsync(new ListPartnerManagersQuery(Guid.NewGuid()), CancellationToken.None);
    }

    [Theory]
    // of who finished, the last to do it; of everyone, who has yet to
    [InlineData(true, null, PartnerTrainingPersonColumn.FinishedAt, true)]
    [InlineData(false, null, PartnerTrainingPersonColumn.FinishedAt, false)]
    [InlineData(true, "name", PartnerTrainingPersonColumn.Name, false)]
    [InlineData(true, "not a column", PartnerTrainingPersonColumn.FinishedAt, true)]
    public void The_people_of_a_training_open_by_what_the_number_is_about(bool onlyFinished, string? sort, PartnerTrainingPersonColumn column, bool descending)
    {
        var query = new PartnerTrainingPeopleQuery(Guid.NewGuid(), onlyFinished, ListAsked.Of(null, null, null, sort, null));

        Assert.Equal(new ColumnOrder<PartnerTrainingPersonColumn>(column, descending), query.Order);
    }
}
