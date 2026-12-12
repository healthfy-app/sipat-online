namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The requests someone of the company lets in, refuses or hands back, and whether the pictures they sent go with them.</summary>
public sealed record SignupDecisionRequest(IReadOnlyList<Guid>? Ids, bool WithoutPicture = false);
