using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>Makes the account asked for, or refuses it.</summary>
internal sealed class FakeNewAccounts : IUserAccountStore
{
    public string? Password { get; private set; }

    public DomainError? Refusal { get; set; }

    public Task<Result<User>> CreateAsync(User user, string initialPassword, string role, CancellationToken cancellationToken)
    {
        Password = initialPassword;
        return Task.FromResult(Refusal is { } refusal ? Result<User>.Failure(refusal) : Result<User>.Success(user));
    }

    public Task<User?> FindAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<Page<ListedAccount>> ListParticipantsAsync(TenantId tenantId, PageRequest page, PeopleScope scope, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<Result<User>> UpdateAsync(User user, CancellationToken cancellationToken) => throw new NotSupportedException();
}
