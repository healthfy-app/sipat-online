namespace SipatOnline.Tenancy.Application.Companies;

/// <param name="Plan">The plan by its name, as the operator sent it.</param>
public sealed record ChangeCompanyPlanCommand(Guid CompanyId, string? Plan);
