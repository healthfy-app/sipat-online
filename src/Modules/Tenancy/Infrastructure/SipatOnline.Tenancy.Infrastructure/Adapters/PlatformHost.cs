using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Configuration;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

public sealed class PlatformHost(IOptions<TenantRuntimeOptions> options) : IPlatformHost
{
    public bool Matches(string host) => options.Value.IsPlatformHost(host);
}
