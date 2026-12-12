namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Someone waiting, as they are checked against what the company knows. <c>Login</c> is null when it was made from the name: it gives way to whoever has it.</summary>
public sealed record SignupAsking(Guid Id, string Name, string NameKey, string? Registration, string? Login)
{
    public static SignupAsking Of(SignupQueueRow row) => new(row.Id, row.Name, row.NameKey, row.Registration, row.LoginGenerated ? null : row.NormalizedLogin);
}
