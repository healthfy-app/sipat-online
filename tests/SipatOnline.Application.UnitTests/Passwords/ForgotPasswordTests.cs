using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Passwords;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Passwords;

/// <summary>
/// "Esqueci minha senha": the link goes to who has an e-mail, the request to who takes care of the account otherwise, and
/// the answer never tells whether the login exists.
/// </summary>
public sealed class ForgotPasswordTests
{
    private const string Host = "aurora.sipatonline.com";
    private static readonly TenantId Aurora = new(Guid.Parse("30000000-0000-0000-0000-000000000003"));
    private static readonly Guid Ana = Guid.Parse("a0000000-0000-0000-0000-00000000000a");

    [Fact]
    public async Task An_account_with_e_mail_gets_the_link_and_nobody_is_asked_for_help()
    {
        var world = new World { Account = new RecoveryAccount(Ana, HasEmail: true, Administrator: false) };

        var result = await world.Forgot().HandleAsync(new ForgotPasswordCommand(Host, " Mat-001 "), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(Ana, world.Mailed);
        Assert.Null(world.Helped);
        Assert.Equal((Aurora, "Mat-001"), world.Looked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_account_without_e_mail_is_told_to_who_takes_care_of_it(bool administrator)
    {
        var world = new World { Account = new RecoveryAccount(Ana, HasEmail: false, administrator) };

        var result = await world.Forgot().HandleAsync(new ForgotPasswordCommand(Host, "Mat-001"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(world.Mailed);
        Assert.Equal((Aurora.Value, Ana, administrator), world.Helped);
    }

    [Fact]
    public async Task A_login_nobody_has_hears_the_same_answer_and_nothing_leaves()
    {
        var world = new World();

        var result = await world.Forgot().HandleAsync(new ForgotPasswordCommand(Host, "ninguem"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(world.Mailed);
        Assert.Null(world.Helped);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task No_login_hears_the_same_answer_without_looking(string? login)
    {
        var world = new World { Account = new RecoveryAccount(Ana, true, false) };

        var result = await world.Forgot().HandleAsync(new ForgotPasswordCommand(Host, login), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(world.Looked);
    }

    [Fact]
    public async Task The_operation_s_address_has_no_company_and_nothing_leaves()
    {
        var world = new World { Company = null, Account = new RecoveryAccount(Ana, true, false) };

        var result = await world.Forgot().HandleAsync(new ForgotPasswordCommand("ops.sipatonline.com", "Mat-001"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Null(world.Looked);
        Assert.Null(world.Mailed);
    }

    [Fact]
    public async Task Too_many_asks_of_one_login_are_refused_on_a_budget_apart_from_the_login_s()
    {
        var world = new World { TriesLeft = false, Account = new RecoveryAccount(Ana, true, false) };

        var result = await world.Forgot().HandleAsync(new ForgotPasswordCommand(Host, "Mat-001"), CancellationToken.None);

        Assert.Equal(IdentityErrors.TooManySignIns, result.Error);
        Assert.Equal((Host, "senha:Mat-001"), world.Throttled);
        Assert.Null(world.Mailed);
    }

    private sealed class World : ILoginThrottle, IPasswordRecoveryStore, IPasswordLinkMail, IPasswordHelp, ITenantContext, ICurrentActor, ICompanyReach
    {
        public TenantId? Company { get; init; } = Aurora;
        public bool TriesLeft { get; init; } = true;
        public RecoveryAccount? Account { get; init; }

        public (string Host, string? Login)? Throttled { get; private set; }
        public (TenantId Company, string Login)? Looked { get; private set; }
        public Guid? Mailed { get; private set; }
        public (Guid Company, Guid User, bool Administrator)? Helped { get; private set; }

        public ForgotPassword Forgot() => new(new UserAccess(this, this, this), this, this, this, this);

        public TenantId? CurrentTenantId => Company;
        public string? UserId => null;
        public bool IsInRole(string role) => false;
        ValueTask<CompanyReach> ICompanyReach.CurrentAsync(CancellationToken cancellationToken) => ValueTask.FromResult(CompanyReach.Collaborator);

        public Task<bool> TryAcquireAsync(string host, string? loginIdentifier, CancellationToken cancellationToken)
        {
            Throttled = (host, loginIdentifier);
            return Task.FromResult(TriesLeft);
        }

        public Task<RecoveryAccount?> FindAsync(TenantId tenantId, string loginIdentifier, CancellationToken cancellationToken)
        {
            Looked = (tenantId, loginIdentifier);
            return Task.FromResult(Account);
        }

        public Task<Result<Done>> RedeemAsync(TenantId tenantId, Guid userId, string key, string newPassword, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        Task IPasswordLinkMail.AskAsync(Guid userId, CancellationToken cancellationToken)
        {
            Mailed = userId;
            return Task.CompletedTask;
        }

        Task IPasswordHelp.AskAsync(Guid tenantId, Guid userId, bool administrator, CancellationToken cancellationToken)
        {
            Helped = (tenantId, userId, administrator);
            return Task.CompletedTask;
        }
    }
}
