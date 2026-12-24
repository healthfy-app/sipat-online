using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>What the sheet comes to as the screen reads it, with the units and sectors it adds to the company's lists.</summary>
public sealed record ImportReport(ImportResult Result, IReadOnlyList<CatalogAddition> NewUnits, IReadOnlyList<CatalogAddition> NewSectors)
{
    public static ImportReport Of(ImportPlan plan, ImportCompany company)
    {
        // only what an accepted line uses: a refused line adds nothing to the lists
        var placed = plan.Creates.Select(created => (created.Person.UnitId, created.Person.SectorId))
            .Concat(company.People.Values.Select(person => (person.UnitId, person.SectorId))).ToArray();
        var usedUnits = placed.Select(place => place.UnitId).OfType<Guid>().ToHashSet();
        var usedSectors = placed.Select(place => place.SectorId).OfType<Guid>().ToHashSet();
        var newUnits = company.Units.Added.Where(unit => usedUnits.Contains(unit.Id)).ToArray();
        var newSectors = company.Sectors.Added.Where(sector => usedSectors.Contains(sector.Id)).ToArray();
        var credentials = plan.Creates.Select(created => created.Credential)
            .Concat(plan.NewPasswords.Select(change => change.Credential)).OrderBy(credential => credential.Row).ToArray();
        var unplaced = company.Units.HasAny
            ? plan.Creates.Select(created => created.Person.UnitId).Concat(plan.Touched.Select(person => person.UnitId)).Count(unit => unit is null)
            : 0;
        return new ImportReport(
            new ImportResult(plan.Creates.Count, plan.Updated, plan.Unchanged, plan.Rejected, credentials,
                newUnits.Select(unit => unit.Name).ToArray(), newSectors.Select(sector => sector.Name).ToArray(), unplaced, plan.NewPasswords.Count),
            newUnits,
            newSectors);
    }
}
