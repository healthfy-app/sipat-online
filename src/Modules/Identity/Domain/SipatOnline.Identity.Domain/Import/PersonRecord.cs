namespace SipatOnline.Identity.Domain.Import;

/// <summary>What a sheet may change of someone who exists.</summary>
public sealed record PersonRecord(string DisplayName, string? RegistrationNumber, string? Email, string? Phone, Guid? UnitId, Guid? SectorId)
{
    /// <summary>With what a line informs, a blank keeping what is there.</summary>
    /// <param name="nameIsTheirs">The person chose the name themselves: the sheet does not change it.</param>
    public PersonRecord With(SheetLine line, LinePlace place, bool nameIsTheirs) => new(
        nameIsTheirs ? DisplayName : line.Name ?? DisplayName,
        line.Registration ?? RegistrationNumber,
        line.Email ?? Email,
        line.Phone ?? Phone,
        place.UnitId ?? UnitId,
        place.SectorId ?? SectorId);
}
