using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>Whom the desk is looking for among who waits: of the scope, by one link, and whose name or registration has the term, when given.</summary>
public sealed record SignupSearch(PeopleScope Scope, Guid? LinkId = null, string? Term = null);
