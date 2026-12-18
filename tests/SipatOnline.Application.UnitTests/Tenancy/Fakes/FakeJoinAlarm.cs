using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>The companies the operation was told to turn off by hand, with why.</summary>
internal sealed class FakeJoinAlarm : IJoinAlarm
{
    public List<(Guid Company, string Code)> Raised { get; } = [];

    public void CompanyStayedOn(SiteOrder order, Guid companyId, DomainError error) => Raised.Add((companyId, error.Code));
}
