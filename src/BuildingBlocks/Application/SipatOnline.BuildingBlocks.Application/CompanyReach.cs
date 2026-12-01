using System.Text.Json.Serialization;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>What an account is in a company. Each level is above the ones before it, and everyone is also a collaborator.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CompanyLevel>))]
public enum CompanyLevel
{
    Collaborator = 0,

    /// <summary>Takes care of some units.</summary>
    Coordinator = 1,

    /// <summary>Takes care of the whole company.</summary>
    Administrator = 2,

    /// <summary>SIPAT Online, which takes care of every company.</summary>
    Operation = 3,
}

/// <summary>What one account may do about another. Each one brings the ones before it.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<AccountPower>))]
public enum AccountPower
{
    /// <summary>It is as if the other did not exist.</summary>
    None = 0,

    /// <summary>To see them, and how far they got.</summary>
    See = 1,

    /// <summary>To change their record: name, registration, contact, unit and sector.</summary>
    Record = 2,

    /// <summary>To change their account: login, password, access and deletion.</summary>
    Account = 3,
}

/// <summary>
/// How far whoever is asking reaches in the company of the request: their level, and the units it covers. It is the one
/// place that knows the rule; every list, every change and every screen asks it.
/// </summary>
public sealed class CompanyReach
{
    private readonly HashSet<Guid>? units;

    private CompanyReach(CompanyLevel level, HashSet<Guid>? units)
    {
        Level = level;
        this.units = units;
    }

    /// <summary>The operation: the whole company, and the accounts of who administrates it.</summary>
    public static CompanyReach Operation { get; } = new(CompanyLevel.Operation, null);

    /// <summary>An administrator: the whole company.</summary>
    public static CompanyReach Administrator { get; } = new(CompanyLevel.Administrator, null);

    /// <summary>A collaborator: nobody's but their own.</summary>
    public static CompanyReach Collaborator { get; } = new(CompanyLevel.Collaborator, []);

    public CompanyLevel Level { get; }

    /// <summary>The units reached; null is the whole company, with who has no unit.</summary>
    public IReadOnlyCollection<Guid>? Units => units;

    /// <summary>Reaches the whole company.</summary>
    public bool WholeCompany => units is null;

    /// <summary>Administrates something: the company, or at least one unit.</summary>
    public bool Manages => units is null || units.Count > 0;

    /// <summary>A coordinator of these units; of none, they are a collaborator like any other.</summary>
    public static CompanyReach Coordinator(IEnumerable<Guid> coordinated)
    {
        var units = coordinated.ToHashSet();
        return units.Count == 0 ? Collaborator : new CompanyReach(CompanyLevel.Coordinator, units);
    }

    /// <summary>The people reached, out of the ones a page asks for. No list of people is read without it.</summary>
    public PeopleScope Narrow(PeopleScope asked)
    {
        if (units is null) return asked;
        // who has no unit is of none of theirs
        if (asked.OnlyUnplaced) return PeopleScope.Of([]);
        return asked.Units is null ? PeopleScope.Of(units) : PeopleScope.Of(asked.Units.Where(units.Contains).ToArray());
    }

    /// <summary>Whether someone of this unit (or of none) is reached.</summary>
    public bool Covers(Guid? unitId) => units is null || (unitId is { } unit && units.Contains(unit));

    /// <summary>
    /// Whether a training for these groups is theirs to see: for the whole company, for a sector of every unit, or for a
    /// unit they reach. <paramref name="targetUnits"/> is the unit of each group (null: every unit); none is the whole company.
    /// </summary>
    public bool Sees(IReadOnlyCollection<Guid?> targetUnits) =>
        units is null || (units.Count > 0 && (targetUnits.Count == 0 || targetUnits.Any(unit => unit is null || units.Contains(unit.Value))));

    /// <summary>Whether it is theirs to change: every group of it is a unit they reach.</summary>
    public bool Owns(IReadOnlyCollection<Guid?> targetUnits) =>
        units is null || (targetUnits.Count > 0 && targetUnits.All(unit => unit is { } named && units.Contains(named)));

    /// <summary>
    /// Who touches whom. Nobody touches an account of their own level or above, nor their own level; an administrator
    /// still corrects the record of another one and their own. Who is out of reach is as if they did not exist.
    /// </summary>
    public AccountPower Over(CompanyLevel other, Guid? otherUnit, bool self) => Level switch
    {
        CompanyLevel.Operation => AccountPower.Account,
        CompanyLevel.Administrator => self || other >= CompanyLevel.Administrator ? AccountPower.Record : AccountPower.Account,
        CompanyLevel.Coordinator => !Covers(otherUnit) ? AccountPower.None
            : self || other >= CompanyLevel.Coordinator ? AccountPower.See : AccountPower.Account,
        _ => AccountPower.None,
    };
}

/// <summary>Reads how far whoever is asking reaches. One answer per request.</summary>
public interface ICompanyReach
{
    ValueTask<CompanyReach> CurrentAsync(CancellationToken cancellationToken);
}
