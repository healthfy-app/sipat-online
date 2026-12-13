namespace SipatOnline.Identity.Application.Platform;

public sealed record ChangeUnitCityCommand(Guid CompanyId, Guid UnitId, int? CityCode, string? Contact, string? Address);
