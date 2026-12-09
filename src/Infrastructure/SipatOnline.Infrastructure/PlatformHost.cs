using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure;

public sealed class PlatformHost(IOptions<TenantRuntimeOptions> options) : IPlatformHost
{
    public bool Matches(string host) => options.Value.IsPlatformHost(host);
}
