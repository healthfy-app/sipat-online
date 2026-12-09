using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies.Fakes;

/// <summary>Who is asking: the operation, a company's administrator, or an operator the platform cannot name.</summary>
internal sealed class FakeCurrentActor(string role, string? userId) : ICurrentActor
{
    public static FakeCurrentActor Operator => new(PlatformRoles.PlatformOperator, "operator-1");

    public static FakeCurrentActor Administrator => new(PlatformRoles.ClientAdmin, "admin-1");

    public static FakeCurrentActor NamelessOperator => new(PlatformRoles.PlatformOperator, " ");

    public string? UserId { get; } = userId;

    public bool IsInRole(string candidate) => string.Equals(role, candidate, StringComparison.Ordinal);
}
