using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>Portals under sipat.test, where the operation answers at "ops".</summary>
internal sealed class FakePortalAddresses : IPortalAddresses
{
    public string Operation => Of("ops");

    public string Of(string key) => $"https://{key}.sipat.test";

    public bool IsOperation(string key) => key == "ops";
}
