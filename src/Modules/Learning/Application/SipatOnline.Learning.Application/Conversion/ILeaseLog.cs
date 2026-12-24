namespace SipatOnline.Learning.Application.Conversion;

/// <summary>What the renewal of a lease reports.</summary>
public interface ILeaseLog
{
    /// <summary>Another worker owns the job now: its conversion stops.</summary>
    void NoLongerOwned(Guid jobId);

    /// <summary>The lease ran out before it could be renewed: the conversion stops.</summary>
    void Expired(Guid jobId, Exception exception);

    /// <summary>One renewal failed; the next one is still in time.</summary>
    void NotRenewed(Guid jobId, Exception exception);
}
