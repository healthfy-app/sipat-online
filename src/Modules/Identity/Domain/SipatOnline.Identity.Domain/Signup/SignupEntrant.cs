using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Domain.Signup;

/// <summary>Who someone comes in as: the name that goes on the certificate, and where they work.</summary>
public sealed record SignupEntrant(string Name, Guid? UnitId, Guid? SectorId)
{
    /// <summary>
    /// The HR list speaks for who is on it: its name counts, so the certificate comes out right however it was typed, and so
    /// do the unit and the sector it has. What it does not say stays as it was written on the form, or corrected at the desk.
    /// </summary>
    public SignupEntrant By(ListedPerson? listed)
    {
        if (listed is null) return this;
        var unit = listed.UnitId ?? UnitId;
        // a sector written on the form is one of the unit written with it
        return new SignupEntrant(listed.Name, unit, listed.SectorId ?? (unit == UnitId ? SectorId : null));
    }
}
