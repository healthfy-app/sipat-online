using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>What each company agreed to and was given for the videos it sends itself.</summary>
public interface ICompanyVideoAccounts
{
    Task<bool> HasAcceptedTermsAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>False when they had been accepted before: the first time is the one that stays.</summary>
    Task<bool> AcceptTermsAsync(Guid companyId, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>Holds the company's room until the transaction ends: whoever else is about to take some of it waits.</summary>
    Task HoldAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>The room of the company and what its videos take, without <paramref name="except"/>.</summary>
    Task<CompanyVideoRoom> RoomAsync(Guid companyId, Guid? except, CancellationToken cancellationToken);

    /// <summary>Null puts the standard room back. False when it was the room the company already had.</summary>
    Task<bool> SetQuotaAsync(Guid companyId, long? bytes, CancellationToken cancellationToken);
}
