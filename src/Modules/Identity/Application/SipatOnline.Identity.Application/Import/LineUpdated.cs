namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// A line about someone who exists. <c>Changed</c>: it changes their record. <c>Password</c>: what it brings as their
/// password, when it may become theirs.
/// </summary>
public sealed record LineUpdated(bool Changed, ImportPerson Person, string? Password) : LineOutcome;
