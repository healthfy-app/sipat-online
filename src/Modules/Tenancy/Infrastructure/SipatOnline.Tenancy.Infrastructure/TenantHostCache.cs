using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Addresses;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>
/// Which company or partner a subdomain belongs to, or none (unknown or deactivated): every request resolves its company by
/// host. Saving or creating a company forgets its entry.
/// </summary>
public sealed class TenantHostCache(TimeProvider clock, IOptions<TenancyOptions> options) : AnswerCache<string, HostTenant?>(clock, options);
