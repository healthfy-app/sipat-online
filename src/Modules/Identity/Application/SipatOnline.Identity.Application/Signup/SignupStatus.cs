namespace SipatOnline.Identity.Application.Signup;

/// <summary>Where a request stands: waiting for someone of the company, let in, or refused.</summary>
public enum SignupStatus
{
    Pending = 0,
    Approved = 1,
    Refused = 2
}
