using SipatOnline.BuildingBlocks.Application.Plans;

namespace SipatOnline.Identity.Application.Users;

public sealed record PlatformCompanyOverview(
    Guid Id,
    string Key,
    string Name,
    bool IsActive,
    DateTimeOffset CreatedAt,
    int EmployeeCount,
    int AdministratorCount,
    int TotalUserCount,
    string Plan = nameof(CompanyPlan.Diamante),
    // the company's portal logo, so the operator recognizes it in the list; null when it has none
    string? LogoReference = null,
    // how many participants the company may have, as it was sold; null is no limit
    int? MaxPeople = null,
    // the company has the 3D character on, as every company starts; off, each person's avatar is its picture
    bool Avatar3d = false,
    // a demonstration, not a client
    bool IsDemo = false,
    // the IBGE code of the company's city; null until the operation says where it is
    int? CityCode = null,
    // how to reach the company and where it is, for the operation's map
    string? Contact = null,
    string? Address = null,
    // the login page takes the signup of who has no login, as every company starts
    bool LoginSignup = true,
    // the partner (reseller) that takes care of the company; null when it is the operation's own
    Guid? PartnerId = null,
    string? PartnerName = null,
    // the last day the company is open; null is no term
    DateOnly? AccessUntil = null,
    // how many times the company was opened again: renewals bought on the site and not undone, and the operation's reopenings
    int Renewals = 0);
