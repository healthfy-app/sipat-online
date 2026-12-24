using SipatOnline.Learning.Application.CompanyVideos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Application.UnitTests.Learning.Fakes.Videos;

/// <summary>What the one company of the test agreed to and was given; the room asked for is the one said here.</summary>
internal sealed class FakeCompanyVideoAccounts(bool termsAccepted = true) : ICompanyVideoAccounts
{
    public bool TermsAccepted { get; private set; } = termsAccepted;

    public CompanyVideoRoom Room { get; init; } = new(UsedBytes: 0, QuotaBytes: CompanyVideoQuota.StandardBytes);

    /// <summary>The company whose room was held for the last video.</summary>
    public Guid? Held { get; private set; }

    /// <summary>The video left out of the last count.</summary>
    public Guid? Except { get; private set; }

    /// <summary>The room the operation gave a company; null while it has the standard one.</summary>
    public (Guid Company, long Bytes)? QuotaSet { get; set; }

    public Task<bool> HasAcceptedTermsAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(TermsAccepted);

    public Task<bool> AcceptTermsAsync(Guid companyId, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var first = !TermsAccepted;
        TermsAccepted = true;
        return Task.FromResult(first);
    }

    public Task HoldAsync(Guid companyId, CancellationToken cancellationToken)
    {
        Held = companyId;
        return Task.CompletedTask;
    }

    public Task<CompanyVideoRoom> RoomAsync(Guid companyId, Guid? except, CancellationToken cancellationToken)
    {
        Except = except;
        return Task.FromResult(Room);
    }

    public Task<bool> SetQuotaAsync(Guid companyId, long? bytes, CancellationToken cancellationToken)
    {
        var before = QuotaSet;
        QuotaSet = bytes is { } room ? (companyId, room) : null;
        return Task.FromResult(QuotaSet != before);
    }
}
