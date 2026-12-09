using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Someone on the list, what they are in the company, and what whoever asked may do about them.</summary>
public sealed record Participant(User User, CompanyLevel? Level, AccountPower? Power);
