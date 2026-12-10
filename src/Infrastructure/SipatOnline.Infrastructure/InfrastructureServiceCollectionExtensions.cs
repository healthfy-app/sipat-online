using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.DependencyInjection.Extensions;
using FluentValidation;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure.Auditing;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Tenancy.Application.Provisioning;
using SipatOnline.Tenancy.Application.Branding;
using SipatOnline.Tenancy.Domain.Tenants;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddSipatInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<TenantRuntimeOptions>()
            .Bind(configuration.GetSection(TenantRuntimeOptions.SectionName))
            // the first company is optional (a production that starts empty has none): its ID, key and name come together or not at all
            .Validate(
                options => (options.Id == Guid.Empty && string.IsNullOrWhiteSpace(options.Key) && string.IsNullOrWhiteSpace(options.Name)) ||
                           (options.Id != Guid.Empty && TenantKey.Create(options.Key).IsSuccess && !string.IsNullOrWhiteSpace(options.Name)),
                "The first tenant ID, key and name must be configured together (or all left out).")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.BaseDomain) &&
                           Uri.CheckHostName(options.BaseDomain.Trim().TrimEnd('.')) == UriHostNameType.Dns,
                "A valid tenant base domain must be configured.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.PlatformHost) &&
                           Uri.CheckHostName(options.PlatformHost.Trim().TrimEnd('.')) == UriHostNameType.Dns &&
                           !string.Equals(
                               options.PlatformHost.Trim().TrimEnd('.'),
                               options.BaseDomain.Trim().TrimEnd('.'),
                               StringComparison.OrdinalIgnoreCase),
                "A platform host distinct from the tenant base domain must be configured.")
            .ValidateOnStart();

        services.AddOptions<BootstrapAdminOptions>()
            .Bind(configuration.GetSection(BootstrapAdminOptions.SectionName))
            .Validate(
                options =>
                {
                    var hasLogin = !string.IsNullOrWhiteSpace(options.LoginIdentifier);
                    var hasName = !string.IsNullOrWhiteSpace(options.DisplayName);
                    var hasPassword = !string.IsNullOrEmpty(options.Password);
                    return (!hasLogin && !hasName && !hasPassword) || (hasLogin && hasName && hasPassword);
                },
                "Bootstrap admin login, display name, and password must be configured together.")
            .ValidateOnStart();

        services.AddOptions<PlatformOperatorOptions>()
            .Bind(configuration.GetSection(PlatformOperatorOptions.SectionName))
            .Validate(
                options =>
                {
                    var hasLogin = !string.IsNullOrWhiteSpace(options.LoginIdentifier);
                    var hasName = !string.IsNullOrWhiteSpace(options.DisplayName);
                    var hasPassword = !string.IsNullOrEmpty(options.Password);
                    return !hasPassword || (hasLogin && hasName);
                },
                "A platform operator password requires a login and display name.")
            .ValidateOnStart();

        services.AddOptions<DevelopmentSampleParticipantOptions>()
            .Bind(configuration.GetSection(DevelopmentSampleParticipantOptions.SectionName))
            .Validate(
                options =>
                {
                    var hasLogin = !string.IsNullOrWhiteSpace(options.LoginIdentifier);
                    var hasName = !string.IsNullOrWhiteSpace(options.DisplayName);
                    var hasPassword = !string.IsNullOrEmpty(options.Password);
                    return (!hasLogin && !hasName && !hasPassword) || (hasLogin && hasName && hasPassword);
                },
                "Development learning participant login, display name, and password must be configured together.")
            .ValidateOnStart();

        services.AddOptions<LearningProgressOptions>()
            .Bind(configuration.GetSection(LearningProgressOptions.SectionName))
            .Validate(
                options => options.CompletionThresholdPercent is >= 1 and <= 100,
                "Learning completion threshold must be between 1 and 100.")
            .ValidateOnStart();

        services.AddDbContext<PlatformDbContext>((serviceProvider, options) =>
        {
            var connectionString = serviceProvider
                .GetRequiredService<IConfiguration>()
                .GetConnectionString("SipatOnline");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "ConnectionStrings:SipatOnline must be configured with User Secrets or an environment variable.");
            }

            // PostgreSQL JIT adds ~250 ms to small catalog queries with join plans.
            var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
            if (string.IsNullOrWhiteSpace(builder.Options))
            {
                builder.Options = "-c jit=off";
            }

            options.UseNpgsql(
                builder.ConnectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(PlatformDbContext).Assembly.FullName));
        });

        // Keys live in the database so every instance (and every restart) reads the same ring.
        services.AddDataProtection()
            .SetApplicationName(DataProtectionSetup.ApplicationName)
            .PersistKeysToDbContext<PlatformDbContext>();

        services.AddIdentity<PlatformIdentityUser, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = false;
                // Senhas compartilhadas com operadores: a única regra é ter ao menos 6 caracteres.
                options.Password.RequiredLength = 6;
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

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                "ManagePlatform",
                policy => policy.RequireRole(PlatformRoles.PlatformOperator));
            // what is of the whole company: its administrators, and the operation inside it
            options.AddPolicy(
                "ManageCompany",
                policy => policy.RequireRole(PlatformRoles.ClientAdmin, PlatformRoles.PlatformOperator));
            // what is of the units: the coordinators too, and what is behind the door reaches only theirs (ICompanyReach)
            options.AddPolicy(
                "ManageUnits",
                policy => policy.RequireRole(PlatformRoles.ClientAdmin, PlatformRoles.PlatformOperator, PlatformRoles.Coordinator));
            options.AddPolicy(
                "ParticipateInLearning",
                policy => policy.RequireRole(PlatformRoles.Participant));
        });

        services.AddHttpContextAccessor();
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<RequestTenantContext>();
        services.AddScoped<ITenantContext>(provider => provider.GetRequiredService<RequestTenantContext>());
        services.AddScoped<IRequestTenantContext>(provider => provider.GetRequiredService<RequestTenantContext>());
        services.AddScoped<ICurrentActor, HttpCurrentActor>();
        services.AddScoped<ILearningStore, EfLearningStore>();
        services.AddScoped<ILearningEngagementStore, EfLearningEngagementStore>();
        services.AddScoped<ILessonMediaStore, EfLessonMediaStore>();
        services.AddScoped<LessonMediaAccessService>();
        services.AddScoped<SipatOnline.Learning.Application.Quality.IPlaybackQualityStore, EfPlaybackQualityStore>();
        services.AddScoped<SipatOnline.Learning.Application.Quality.PlaybackQualityService>();
        services.AddScoped<SipatOnline.Learning.Application.Quality.IPlaybackQualityDashboardStore, EfPlaybackQualityDashboardStore>();
        services.AddScoped<SipatOnline.Learning.Application.Quality.PlaybackQualityDashboardService>();
        services.AddScoped<LearningEngagementService>();
        services.AddMemoryCache();
        services.AddScoped<GameRankingService>();
        services.AddScoped<LearningDistributionService>();
        services.AddScoped<SipatPlanService>();
        services.AddScoped<TrainingReach>();
        services.AddScoped<TrainingAudienceService>();
        services.AddScoped<SipatOnline.Infrastructure.Tenancy.TenantPlanService>();
        // the signup by a company's link: the public page, the links, who is waiting and the HR list
        services.AddScoped<SipatOnline.Infrastructure.Signup.SignupAccounts>();
        // the company's chat: what it keeps in memory is one for the whole API
        services.AddSingleton<SipatOnline.Infrastructure.Chat.ChatPulse>();
        // the comments under the videos
        // the help: people ask their administration, the administration asks the operation, and the frequent questions
        services.AddSingleton<ICertificatePdfRenderer, CertificatePdfRenderer>();
        // the PDFs of the certificates in R2 (or the local folder), in the tree company / unit / sector / person / date
        services.AddSingleton<CertificateArchiveSignal>();
        services.AddScoped<CertificateArchiver>();
        services.AddHostedService<CertificateArchiveWorker>();
        services.AddSingleton<SipatOnline.Learning.Application.Quality.IPlaybackQualityPdfRenderer, PlaybackQualityPdfRenderer>();
        services.AddScoped<IPlatformCourseCatalogStore, EfPlatformCourseCatalogStore>();
        services.AddScoped<CatalogAccessGrant>();
        services.AddScoped<PlatformCourseCatalogService>();
        ValidatePlaybackProviderSetting(configuration);
        services.AddSingleton<IHostedService>(provider =>
            new PlaybackProviderStartupCheck(provider.GetRequiredService<IHostEnvironment>(), configuration));
        services.AddScoped<IGameModuleStore, EfGameModuleStore>();
        services.AddScoped<GameModuleService>();
        services.AddScoped<ISipatProgramStore, EfSipatProgramStore>();
        services.AddScoped<SipatProgramService>();
        services.AddScoped<DevelopmentLearningSampleInitializer>();
        services.AddScoped<DevelopmentDemoPresentationInitializer>();
        services.AddScoped<DevelopmentEngagementInitializer>();
        services.AddSingleton<DevelopmentSampleVideoProvider>();
        services.AddScoped<DevelopmentCatalogVideoProvider>();
        services.AddScoped<CatalogVideoPlaybackProvider>();
        services.AddScoped<IVideoPlaybackProvider>(provider =>
            GetVideoPlaybackProvider(provider, configuration));
        services.AddScoped<IPlaybackEvidenceVerifier>(provider =>
            GetPlaybackEvidenceVerifier(provider, configuration));
        services.AddScoped<PlatformUserManagementService>();
        services.AddScoped<IApplicationUnitOfWork, EfApplicationUnitOfWork>();
        services.AddScoped<IAuditTrail, EfAuditTrail>();
        services.AddScoped(provider =>
        {
            var options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<LearningProgressOptions>>();
            return new LearningService(
                provider.GetRequiredService<ITenantContext>(),
                provider.GetRequiredService<ICurrentActor>(),
                provider.GetRequiredService<ICompanyReach>(),
                provider.GetRequiredService<ILearningStore>(),
                provider.GetRequiredService<IVideoPlaybackProvider>(),
                provider.GetRequiredService<IPlaybackEvidenceVerifier>(),
                provider.GetRequiredService<IApplicationUnitOfWork>(),
                provider.GetRequiredService<IAuditTrail>(),
                provider.GetRequiredService<TimeProvider>(),
                options.Value.CompletionThresholdPercent);
        });
        services.AddScoped<DatabaseInitializer>();

        return services;
    }

    private static void ValidatePlaybackProviderSetting(IConfiguration configuration)
    {
        var configured = configuration["SipatOnline:Learning:Playback:Provider"];
        if (!string.IsNullOrEmpty(configured) &&
            !string.Equals(configured, "Development", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(configured, "Catalog", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Configure SipatOnline:Learning:Playback:Provider como Development ou Catalog.");
        }
    }

    /// <summary>Stops the API at startup when the development playback provider is set outside development.</summary>
    private sealed class PlaybackProviderStartupCheck(IHostEnvironment environment, IConfiguration configuration)
        : IHostedService
    {
        public Task StartAsync(CancellationToken cancellationToken)
        {
            if (string.Equals(
                    configuration["SipatOnline:Learning:Playback:Provider"],
                    "Development",
                    StringComparison.OrdinalIgnoreCase) &&
                !environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "SipatOnline:Learning:Playback:Provider=Development só pode ser usado em desenvolvimento.");
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static bool UseDevelopmentPlayback(IServiceProvider provider, IConfiguration configuration)
    {
        var configured = configuration["SipatOnline:Learning:Playback:Provider"];
        if (string.Equals(configured, "Development", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(configured, "Catalog", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return provider.GetRequiredService<IWebHostEnvironment>().IsDevelopment() &&
               configuration.GetValue<bool>("SipatOnline:Learning:DevelopmentSampleEnabled");
    }

    private static IVideoPlaybackProvider GetVideoPlaybackProvider(
        IServiceProvider provider,
        IConfiguration configuration) =>
        UseDevelopmentPlayback(provider, configuration)
            ? provider.GetRequiredService<DevelopmentCatalogVideoProvider>()
            : provider.GetRequiredService<CatalogVideoPlaybackProvider>();

    private static IPlaybackEvidenceVerifier GetPlaybackEvidenceVerifier(
        IServiceProvider provider,
        IConfiguration configuration) =>
        UseDevelopmentPlayback(provider, configuration)
            ? provider.GetRequiredService<DevelopmentSampleVideoProvider>()
            : provider.GetRequiredService<CatalogVideoPlaybackProvider>();
}
