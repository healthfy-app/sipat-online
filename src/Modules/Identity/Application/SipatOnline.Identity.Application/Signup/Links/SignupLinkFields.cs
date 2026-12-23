using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>What a page says a form asks, and how a link lets people in.</summary>
public static class SignupLinkFields
{
    /// <summary><c>none</c>, <c>optional</c> or <c>required</c>; anything else is not a field.</summary>
    public static bool TryRead(string? value, out SignupField field)
    {
        (var known, field) = value switch
        {
            "none" => (true, SignupField.None),
            "optional" => (true, SignupField.Optional),
            "required" => (true, SignupField.Required),
            _ => (false, SignupField.None)
        };
        return known;
    }

    public static SignupGate Gate(bool direct, bool rosterOnly) =>
        direct ? SignupGate.Direct : rosterOnly ? SignupGate.RosterOnly : SignupGate.Approval;

    /// <summary>The four fields of a form, when all four are known.</summary>
    public static (SignupField Registration, SignupField Email, SignupField Phone, SignupField Picture)? TryReadAll(
        string? registration, string? email, string? phone, string? picture) =>
        TryRead(registration, out var r) && TryRead(email, out var e) && TryRead(phone, out var p) && TryRead(picture, out var i)
            ? (r, e, p, i)
            : null;
}
