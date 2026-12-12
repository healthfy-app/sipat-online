namespace SipatOnline.Identity.Application.Signup;

/// <summary>What a link asks of who signs up: nothing, something they may leave empty, or something they must give.</summary>
public enum SignupField
{
    None = 0,
    Optional = 1,
    Required = 2
}
