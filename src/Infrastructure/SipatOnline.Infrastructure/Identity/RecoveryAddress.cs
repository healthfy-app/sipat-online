using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Identity;

/// <summary>
/// Where the link of a forgotten password goes: the e-mail written on the account or, without one, the login when it is an
/// e-mail (the administrator a purchase on the site creates signs in with theirs, and the account keeps no other).
/// </summary>
public static class RecoveryAddress
{
    public static string? Of(string? email, string? login) => Address(email) ?? Address(login);

    private static string? Address(string? text) => text?.Trim() is { } written && EmailAddress.IsOne(written) ? written : null;
}
