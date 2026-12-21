namespace SipatOnline.Learning.Application.Distribution;

/// <summary>The days of a company's live trainings, given to the people who should have them.</summary>
public interface IDayAssignments
{
    /// <summary>Gives every active participant of the company each live day that is for them and they do not have.</summary>
    Task<int> CatchUpAsync(Guid tenantId, CancellationToken token);
}
