using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Signup.Desk;

public sealed record ListCleanSignupsQuery(PeopleScope Scope, Guid? LinkId);
