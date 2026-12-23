namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The videos a company sent itself and what it may still send.</summary>
/// <param name="CanSend">Its plan has internal videos.</param>
public sealed record CompanyVideoLibrary(
    IReadOnlyList<CompanyVideo> Videos, long UsedBytes, long QuotaBytes, bool TermsAccepted, bool CanSend);
