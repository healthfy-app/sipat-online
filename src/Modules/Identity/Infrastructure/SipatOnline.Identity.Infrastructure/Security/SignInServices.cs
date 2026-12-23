using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Infrastructure.Adapters;
using SipatOnline.Identity.Infrastructure.Persistence;
using SipatOnline.Identity.Infrastructure.Queries;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Security;

/// <summary>How a person signs in and stays signed in: the password, the wrong ones, the session and the link of a forgotten password.</summary>
internal static class SignInServices
{
    public static IServiceCollection AddSignIn(this IServiceCollection services)
    {
        services.AddPasswords();
        services.AddSession();
        services.AddPasswordRecovery();
        services.AddScoped<IUserSignInService, AspNetUserSignInService>();
        services.AddScoped<ISessionQueries, EfSessionQueries>();
        services.AddScoped<IVideoStorageOrigin, LearningVideoStorageOrigin>();
        services.AddScoped<ClosedTerm>();
        services.AddOptions<LoginRateLimitOptions>().BindConfiguration(LoginRateLimitOptions.SectionName);
        services.AddScoped<ILoginThrottle, LoginAttemptLimiter>();
        services.AddScoped<ILoginAttemptCounter, EfLoginAttemptCounter>();
        return services;
    }

    private static void AddPasswords(this IServiceCollection services)
    {
        services.AddIdentity<PlatformIdentityUser, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = false;
                // whoever operates a machine gets the password from someone else: its length is the only rule
                options.Password.RequiredLength = SignupPassword.MinimumLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                // short: the per-login rate limit (LoginAttemptLimiter) already stops brute force, and a
                // guessable registration number must not let anyone keep a colleague out for long
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<PlatformDbContext>()
            .AddDefaultTokenProviders();
        // the session says which company it is of, and whether there are units
        services.AddScoped<IUserClaimsPrincipalFactory<PlatformIdentityUser>, TenantClaimsPrincipalFactory>();
        services.AddScoped<ICredentialStore, EfCredentialStore>();
        services.AddScoped<IPasswordRules, IdentityPasswordRules>();
    }

    private static void AddSession(this IServiceCollection services)
    {
        // how long a session outlives a deactivated account or a reset password (the framework's own 30 minutes is too long)
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(5));
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "__Host-SipatOnline.Auth";
            options.Cookie.Path = "/";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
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
        services.AddOptions<PasswordRecoveryOptions>().BindConfiguration(PasswordRecoveryOptions.SectionName);
        // the only token of this provider that travels; the e-mail says the same time
        services.AddOptions<DataProtectionTokenProviderOptions>()
            .Configure<IOptions<PasswordRecoveryOptions>>((tokens, recovery) => tokens.TokenLifespan = recovery.Value.LinkLifetime);
        services.AddScoped<IPasswordRecoveryStore, EfPasswordRecoveryStore>();
    }
}
