using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Import;

/// <summary>The unit and the sector a line gives; null: it gives none, and what the person has stays.</summary>
public sealed record LinePlace(Guid? UnitId, Guid? SectorId)
{
    /// <summary>A name the company does not have yet joins its list with the import; a coordinator's sheet makes no unit.</summary>
    public static Result<LinePlace> Resolve(ImportRow row, ImportPerson? person, ImportCompany company)
    {
        Guid? unitId = null;
        if (!SheetText.IsBlank(row.Unit))
        {
            // another unit's name is, to a coordinator, the same as one that does not exist
            unitId = company.Units.Resolve(row.Unit!, company.Reach.WholeCompany);
            if (!company.Reach.WholeCompany && !company.Reach.Covers(unitId)) return Result<LinePlace>.Failure(ImportLineErrors.NotYourUnit);
            if (unitId is null) return Result<LinePlace>.Failure(ImportLineErrors.UnitNameTooLong);
        }
        else if (person is null || person.UnitId is null)
        {
            unitId = company.DefaultUnit;
            if (unitId is null && !company.Reach.WholeCompany) return Result<LinePlace>.Failure(ImportLineErrors.UnitMissing);
        }

        Guid? sectorId = null;
        if (!SheetText.IsBlank(row.Sector))
        {
            sectorId = company.Sectors.Resolve(row.Sector!);
            if (sectorId is null) return Result<LinePlace>.Failure(ImportLineErrors.SectorNameTooLong);
        }

        return Result<LinePlace>.Success(new LinePlace(unitId, sectorId));
    }
}
