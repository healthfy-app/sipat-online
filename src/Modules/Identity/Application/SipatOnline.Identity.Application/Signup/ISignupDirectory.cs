namespace SipatOnline.Identity.Application.Signup;

/// <summary>What the signup reads of the company: its name, its places, its HR list, its people and who waits.</summary>
public interface ISignupDirectory
{
    Task<string> CompanyNameAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>The active units, by name, each with its active sectors; only <paramref name="onlyUnit"/> when there is one.</summary>
    Task<IReadOnlyList<SignupUnit>> UnitsAsync(Guid tenant, Guid? onlyUnit, CancellationToken cancellationToken);

    Task<SignupPlace?> SectorAsync(Guid sectorId, CancellationToken cancellationToken);

    /// <summary>The line of the HR list with this registration.</summary>
    Task<SignupRosterLine?> RosterLineAsync(Guid tenant, string registration, CancellationToken cancellationToken);

    /// <summary>Whether the company has an HR list at all.</summary>
    Task<bool> HasRosterAsync(Guid tenant, CancellationToken cancellationToken);

    /// <summary>The names of the people of the company with this login or this registration.</summary>
    Task<IReadOnlyList<string>> OwnerNamesAsync(Guid tenant, string normalizedLogin, string registration, CancellationToken cancellationToken);

    /// <summary>Whether someone waits for the company with this login or this registration.</summary>
    Task<bool> IsWaitingAsync(Guid tenant, string normalizedLogin, string registration, CancellationToken cancellationToken);

    /// <summary>The password kept by who waits with this login.</summary>
    Task<string?> WaitingPasswordHashAsync(Guid tenant, string normalizedLogin, CancellationToken cancellationToken);
}
