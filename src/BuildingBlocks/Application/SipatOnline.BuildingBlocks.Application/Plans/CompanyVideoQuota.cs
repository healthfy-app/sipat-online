namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>The room a company has for the videos it sends itself (the plan with internal videos).</summary>
public static class CompanyVideoQuota
{
    /// <summary>20 GB, unless the operation set another for the company.</summary>
    public const long StandardBytes = 20L * 1024 * 1024 * 1024;

    public static long For(long? configured) => configured is > 0 ? configured.Value : StandardBytes;
}
