namespace SipatOnline.Tenancy.Application.Market;

/// <summary>No number takes the one written before away.</summary>
public sealed record ChangeMarketEmployeesCommand(Guid Id, int? Employees);
