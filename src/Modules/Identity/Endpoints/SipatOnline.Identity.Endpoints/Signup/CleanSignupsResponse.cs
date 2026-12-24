namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The requests that have nothing to look at, to be approved together.</summary>
public sealed record CleanSignupsResponse(IReadOnlyList<Guid> Ids);
