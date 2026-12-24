using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

public sealed record ListSignupRequestsQuery(PeopleScope Scope, Guid? LinkId, string? Search, int Offset);
