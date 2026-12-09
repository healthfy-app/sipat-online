using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>An account whoever asks may change, with the company it is of and what it is in it.</summary>
public sealed record ManagedUser(User User, TenantId TenantId, CompanyLevel Level);
