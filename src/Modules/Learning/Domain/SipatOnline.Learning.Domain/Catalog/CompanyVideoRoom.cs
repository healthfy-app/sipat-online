namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>The bytes of a company's own videos and the room it has for them.</summary>
public sealed record CompanyVideoRoom(long UsedBytes, long QuotaBytes)
{
    /// <summary>Whether <paramref name="bytes"/> more fit beside the ones already there.</summary>
    public bool Fits(long bytes) => UsedBytes + bytes <= QuotaBytes;
}
