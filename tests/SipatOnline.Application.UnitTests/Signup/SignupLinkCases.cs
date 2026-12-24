namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// The cancellation token every test of the signup links passes to the use cases.
/// </summary>
public abstract class SignupLinkCases
{
    protected static readonly CancellationToken None = CancellationToken.None;
}
