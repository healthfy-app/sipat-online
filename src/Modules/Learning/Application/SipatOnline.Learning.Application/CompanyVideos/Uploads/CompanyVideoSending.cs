using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos.Uploads;

/// <summary>
/// Who may send a video as a company: one on the plan with internal videos, that accepted the terms, with room for what it
/// is sending. On success the request may send videos as its company, and nothing else.
/// </summary>
public sealed class CompanyVideoSending(
    ITenantContext tenant, ICompanyPlans plans, ICompanyReach reach, ICompanyVideoAccounts accounts, CompanyVideoUploads uploads, CatalogAccessGrant grant)
{
    /// <param name="sizeBytes">The size of the video, when the request says it.</param>
    public async Task<Result<TenantId>> EnterAsync(long? sizeBytes, CancellationToken cancellationToken)
    {
        if (tenant.CurrentTenantId is not { IsEmpty: false } company) return LearningErrors.TenantRequired;
        if (!(await plans.CapabilitiesAsync(cancellationToken)).InternalVideos) return CompanyVideoErrors.PlanRequired;
        if (!await accounts.HasAcceptedTermsAsync(company.Value, cancellationToken))
            return (await reach.CurrentAsync(cancellationToken)).WholeCompany ? CompanyVideoErrors.TermsRequired : CompanyVideoErrors.TermsRequiredOfAdministrator;
        if (sizeBytes is { } size && await accounts.RoomAsync(company.Value, except: null, cancellationToken) is var room && !room.Fits(size))
            return CompanyVideoErrors.QuotaExceeded(room.UsedBytes, room.QuotaBytes);

        grant.Grant(CatalogPermission.SendVideos, company.Value);
        return Result<TenantId>.Success(company);
    }

    /// <summary>
    /// An upload in progress: who may send, and only to an upload their own company opened. Any other is answered as if it
    /// did not exist, so an id learned elsewhere says nothing.
    /// </summary>
    public async Task<Result<TenantId>> ContinueAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var entered = await EnterAsync(sizeBytes: null, cancellationToken);
        if (!entered.IsSuccess) return entered;
        var own = await uploads.OwnAsync(videoId, entered.Value, cancellationToken);
        return own.IsSuccess ? entered : own.Error;
    }
}
