using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Endpoints.UserManagement;

/// <summary><c>Level</c> and <c>Power</c> (what whoever asked may do about them) come in the lists; null in the answer of a change.</summary>
public sealed record UserResponse(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    bool IsActive,
    CompanyLevel? Level = null,
    AccountPower? Power = null);
