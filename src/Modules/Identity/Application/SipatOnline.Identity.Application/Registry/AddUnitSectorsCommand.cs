namespace SipatOnline.Identity.Application.Registry;

public sealed record AddUnitSectorsCommand(Guid UnitId, IReadOnlyList<string>? Names);
