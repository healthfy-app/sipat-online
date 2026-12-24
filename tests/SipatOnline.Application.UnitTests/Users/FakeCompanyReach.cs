using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Application.UnitTests.Users;

internal sealed class FakeCompanyReach(CompanyReach reach) : ICompanyReach
{
    /// <summary>The reach an account of this profile has.</summary>
    public FakeCompanyReach(string role)
        : this(role switch
        {
            PlatformRoles.PlatformOperator => CompanyReach.Operation,
            PlatformRoles.ClientAdmin => CompanyReach.Administrator,
            _ => CompanyReach.Collaborator
        })
    {
    }

    public ValueTask<CompanyReach> CurrentAsync(CancellationToken cancellationToken) => ValueTask.FromResult(reach);
}
