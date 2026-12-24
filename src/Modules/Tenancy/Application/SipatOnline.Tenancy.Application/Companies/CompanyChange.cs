using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>One change of a company's settings, for <see cref="CompanyDesk"/>: what it refuses with, what changes and how the history writes it.</summary>
/// <param name="Forbidden">The answer to whoever is not the operation.</param>
/// <param name="NotFound">The answer when the company is not there.</param>
/// <param name="Apply">The settings as they were asked for, from the ones the company has.</param>
/// <param name="Action">One of <see cref="CompanyAuditActions"/>.</param>
public sealed record CompanyChange(DomainError Forbidden, DomainError NotFound, Func<CompanySettings, CompanySettings> Apply, string Action)
{
    /// <summary>What is wrong with what was asked: said once who asks is known, and before the company is looked for.</summary>
    public DomainError? Invalid { get; init; }

    /// <summary>Recorded even when the company already had it.</summary>
    public bool IsAlwaysRecorded { get; init; }

    /// <summary>What goes on in the same transaction, whether the company changed now or was already as asked.</summary>
    public Func<CancellationToken, Task>? Then { get; init; }
}
