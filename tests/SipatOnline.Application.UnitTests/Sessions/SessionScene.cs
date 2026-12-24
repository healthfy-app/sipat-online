using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Team;

namespace SipatOnline.Application.UnitTests.Sessions;

/// <summary>
/// The sign-in and session use cases over accounts and companies kept in memory.
/// </summary>
public abstract class SessionScene
{
    protected const string Host = "donima.sipatonline.com";

    protected static readonly TenantId Company = new(Guid.Parse("10000000-0000-0000-0000-000000000001"));

    protected static SessionAccount Account(TenantId? company, params string[] roles) =>
        new(Guid.NewGuid(), "Mat-001", "Ana Souza", company, IsActive: true, roles);

    /// <summary>The ports of the sessions over one request: who signed in, the cookie they carry and what the store holds.</summary>
    protected sealed record World : IUserSignInService, ILoginThrottle, IPendingSignups, IVideoStorageOrigin, ISessionQueries,
        ITenantContext, ICurrentActor, ICompanyReach
    {
        public const string VideoOrigin = "https://videos.example.com";

        public TenantId? RequestCompany { get; set; } = Company;
        public bool TriesLeft { get; init; } = true;
        public bool PasswordOpens { get; init; }
        public bool Waiting { get; init; }
        public SessionAccount? Account { get; init; }
        public string? UserId { get; init; }
        public IReadOnlyList<string> CookieRoles { get; init; } = [];
        public IReadOnlyList<CoordinatedUnit> Units { get; set; } = [];

        public (string Host, string? Login)? Throttled { get; private set; }
        public (TenantId Company, string Login, string Password)? SignedInWith { get; private set; }
        public (string Login, string Password)? OperatorSignedInWith { get; private set; }
        public bool AskedWaiting { get; private set; }
        public (TenantId Company, Guid UserId)? UnitsAskedFor { get; private set; }
        public bool Refreshed { get; private set; }
        public bool SignedOut { get; private set; }

        public TenantId? CurrentTenantId => RequestCompany;
        public string? Origin => VideoOrigin;

        public static World SignedIn(SessionAccount account, params string[] cookieRoles) =>
            new() { Account = account, UserId = account.Id.ToString("D"), CookieRoles = cookieRoles };

        public bool IsInRole(string role) => CookieRoles.Contains(role);

        public ValueTask<CompanyReach> CurrentAsync(CancellationToken cancellationToken) => ValueTask.FromResult(CompanyReach.Collaborator);

        public Task<bool> TryAcquireAsync(string host, string? loginIdentifier, CancellationToken cancellationToken)
        {
            Throttled = (host, loginIdentifier);
            return Task.FromResult(TriesLeft);
        }

        public Task<bool> SignInAsync(TenantId tenantId, string loginIdentifier, string password, CancellationToken cancellationToken)
        {
            SignedInWith = (tenantId, loginIdentifier, password);
            return Task.FromResult(PasswordOpens);
        }

        public Task<bool> SignInOperatorAsync(string loginIdentifier, string password, CancellationToken cancellationToken)
        {
            OperatorSignedInWith = (loginIdentifier, password);
            return Task.FromResult(PasswordOpens);
        }

        public Task RefreshAsync(CancellationToken cancellationToken)
        {
            Refreshed = true;
            return Task.CompletedTask;
        }

        public Task SignOutAsync(CancellationToken cancellationToken)
        {
            SignedOut = true;
            return Task.CompletedTask;
        }

        public Task<bool> IsWaitingAsync(string? loginIdentifier, string? password, CancellationToken cancellationToken)
        {
            AskedWaiting = true;
            return Task.FromResult(Waiting);
        }

        public Task<SessionAccount?> AccountAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Account?.Id == userId ? Account : null);

        public Task<SessionAccount?> AccountAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult(Account?.TenantId == tenantId && Account.LoginIdentifier == loginIdentifier ? Account : null);

        public Task<IReadOnlyList<CoordinatedUnit>> UnitsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
        {
            UnitsAskedFor = (tenantId, userId);
            return Task.FromResult(Units);
        }
    }
}
