namespace SipatOnline.Infrastructure.Signup;

/// <summary>The requests someone of the company lets in, refuses or hands back, and whether the pictures they sent go with them.</summary>
public sealed record SignupDecision(IReadOnlyList<Guid>? Ids, bool WithoutPicture = false);
