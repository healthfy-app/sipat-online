namespace SipatOnline.Identity.Application.Signup;

/// <summary>How the request of one device stands: <c>pending</c>, <c>approved</c> or <c>refused</c>, and who it is (nothing once refused).</summary>
public sealed record SignupReceipt(string Status, string? Login = null, string? Name = null, string? Unit = null, string? Sector = null)
{
    public const string Pending = "pending";
    public const string Approved = "approved";
    public const string Refused = "refused";
}
