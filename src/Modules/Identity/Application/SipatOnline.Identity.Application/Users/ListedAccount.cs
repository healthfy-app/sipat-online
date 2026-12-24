using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Someone on a list of the company, and what they are in it.</summary>
public sealed record ListedAccount(User User, AccountStanding Standing);
