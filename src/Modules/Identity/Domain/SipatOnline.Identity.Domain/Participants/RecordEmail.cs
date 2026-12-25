using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Participants;

/// <summary>
/// The e-mail of someone's record. The link of a new password goes to it, so whoever changes it can end up with the
/// account: it takes the power over the account, as the password does, or being the person.
/// </summary>
public static class RecordEmail
{
    public static bool IsTheirsToChange(CompanyReach reach, CompanyLevel level, Guid? unitId, bool self) =>
        self || reach.Over(level, unitId, self) == AccountPower.Account;
}
