using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Signup.Links;

public sealed record ListSignupLinkPeopleQuery(Guid LinkId, ListAsked List);
