namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The company that buys, the address its portal will have and who will run it.</summary>
public sealed record SiteBuyer(string Cnpj, string Company, string Key, string Name, string Email, string Phone);
