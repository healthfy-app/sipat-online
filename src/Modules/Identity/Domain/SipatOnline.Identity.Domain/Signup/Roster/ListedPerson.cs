namespace SipatOnline.Identity.Domain.Signup.Roster;

/// <summary>
/// Someone on the HR list, as who signs up is compared with them: the name, the unit and the sector the company gave, and
/// who already used the line (<c>UserId</c>).
/// </summary>
public sealed record ListedPerson(Guid Id, string Registration, string Name, Guid? UnitId, Guid? SectorId, Guid? UserId)
{
    /// <summary>Whether the line is of whoever gives this name: nobody used it yet, and the name is the one on it.</summary>
    public bool Is(string name) => UserId is null && SignupName.IsSame(name, Name);
}
