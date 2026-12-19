namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>What the operator sets for a company: its plan, how many people it may have, its 3D character whether it is on, and the city it is in, with its contact and address there, and the last day the company is open.</summary>
public sealed record CompanySettings(Guid Id, string Key, CompanyPlan Plan, int? MaxPeople, bool Avatar3dDisabled, bool IsActive, bool IsDemo = false, int? CityCode = null,
    string? Contact = null, string? Address = null, bool DrawEnabled = false, DateOnly? AccessUntil = null,
    bool AwaitingApproval = false);
