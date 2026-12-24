using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Queries;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>How a person signs in and stays signed in: the password, the wrong ones, the session and the link of a forgotten password.</summary>
internal static class SignInServices
{
    public static IServiceCollection AddSignIn(this IServiceCollection services)
    {
        services.AddOptions<AccountSecurityOptions>().BindConfiguration(AccountSecurityOptions.SectionName)
            .Validate(options => options.IsValid, $"{AccountSecurityOptions.SectionName}: the tries and every time must be greater than zero.")
            .ValidateOnStart();
        services.AddPasswords();
        services.AddSession();
        services.AddPasswordRecovery();
        services.AddLoginLimit();
        services.AddScoped<IUserSignInService, AspNetUserSignInService>();
        services.AddScoped<ISessionQueries, EfSessionQueries>();
        services.AddScoped<IVideoStorageOrigin, LearningVideoStorageOrigin>();
        services.AddScoped<ClosedTerm>();
        return services;
    }

    private static void AddPasswords(this IServiceCollection services)
    {
        services.AddIdentity<PlatformIdentityUser, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = false;
                // the length is the only rule: PasswordLengthValidator has all of it
                options.Password.RequiredLength = PasswordLength.Minimum;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddEntityFrameworkStores<PlatformDbContext>()
            .AddPasswordValidator<PasswordLengthValidator>()
            .AddUserManager<AccountManager>()
            .AddDefaultTokenProviders();
        services.AddOptions<IdentityOptions>().Configure<IOptions<AccountSecurityOptions>>((identity, security) =>
        {
            identity.Lockout.MaxFailedAccessAttempts = security.Value.TriesBeforeLockout;
            identity.Lockout.DefaultLockoutTimeSpan = security.Value.Lockout;
        });
        // the session says which company it is of, and whether there are units
        services.AddScoped<IUserClaimsPrincipalFactory<PlatformIdentityUser>, TenantClaimsPrincipalFactory>();
        services.AddScoped<ICredentialStore, EfCredentialStore>();
        services.AddScoped<IPasswordRules, IdentityPasswordRules>();
    }

    private static void AddSession(this IServiceCollection services)
    {
        services.AddOptions<SecurityStampValidatorOptions>()
            .Configure<IOptions<AccountSecurityOptions>>((stamp, security) => stamp.ValidationInterval = security.Value.SessionCheckedEvery);
        services.AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
            .Configure<IOptions<AccountSecurityOptions>>((cookie, security) => cookie.ExpireTimeSpan = security.Value.Session);
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-SipatOnline.Auth";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.SlidingExpiration = true;
            // the API answers with a status: the page to sign in is the portal's
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
    }

    private static void AddPasswordRecovery(this IServiceCollection services)
    {
        services.AddOptions<PasswordRecoveryOptions>().BindConfiguration(PasswordRecoveryOptions.SectionName)
            .Validate(options => options.IsValid,
                $"{PasswordRecoveryOptions.SectionName}: {nameof(PasswordRecoveryOptions.LinkLifetime)} must be greater than zero, and " +
                $"{nameof(PasswordRecoveryOptions.MailRest)} not less.")
            .ValidateOnStart();
        // the only token of this provider that travels; the e-mail says the same time
        services.AddOptions<DataProtectionTokenProviderOptions>()
            .Configure<IOptions<PasswordRecoveryOptions>>((tokens, recovery) => tokens.TokenLifespan = recovery.Value.LinkLifetime);
        services.AddScoped<IPasswordRecoveryStore, EfPasswordRecoveryStore>();
    }

    private static void AddLoginLimit(this IServiceCollection services)
    {
        services.AddOptions<LoginRateLimitOptions>().BindConfiguration(LoginRateLimitOptions.SectionName)
            .Validate(options => options.IsValid, $"{LoginRateLimitOptions.SectionName}: every limit and the time the counts are kept must be greater than zero.")
            .ValidateOnStart();
        services.AddScoped<ILoginThrottle, LoginAttemptLimiter>();
        services.AddScoped<ILoginAttemptCounter, EfLoginAttemptCounter>();
    }
}
