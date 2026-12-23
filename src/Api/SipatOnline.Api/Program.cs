using SipatOnline.Learning.Infrastructure.Conversion;
using SipatOnline.Learning.Infrastructure.Videos;
using System.Threading.RateLimiting;
using System.Net;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Serilog;
using SipatOnline.Api;
using SipatOnline.Api.Endpoints;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Pictures;
using SipatOnline.Identity.Endpoints;
using SipatOnline.Identity.Endpoints.Sessions;
using SipatOnline.Identity.Infrastructure;
using SipatOnline.Identity.Infrastructure.Security;
using SipatOnline.Sipats.Endpoints;
using SipatOnline.Sipats.Infrastructure;
using SipatOnline.Learning.Infrastructure;
using SipatOnline.Engagement.Infrastructure;
using SipatOnline.Engagement.Endpoints;
using SipatOnline.Tenancy.Endpoints;
using SipatOnline.Tenancy.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) =>
{
    loggerConfiguration
        .MinimumLevel.Information()
        .Enrich.FromLogContext()
        .WriteToSipatSinks(context.Configuration, context.HostingEnvironment.EnvironmentName);
    if (!context.HostingEnvironment.IsDevelopment())
    {
        // Outside Development only warnings and errors of the frameworks: every SQL command, every endpoint step
        // and every R2 call at Information would write several lines per request (a save every 10 s per viewer).
        // The one line per request of the request logging stays.
        loggerConfiguration
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
            .MinimumLevel.Override("System.Net.Http.HttpClient", Serilog.Events.LogEventLevel.Warning);
    }
});
builder.AddSipatObservability();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddSipatHealthChecks();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;

    if (builder.Environment.IsDevelopment())
    {
        var developmentProxyHost =
            builder.Configuration["SipatOnline:DevelopmentProxy:Host"] ?? "localhost";
        // In Docker the proxy is the web container: stopped, its name does not resolve, and restarted it may come
        // back with another address. So the private networks a local Docker uses are trusted too (Development only),
        // and the API starts and keeps working whichever order the containers come up in.
        try
        {
            foreach (var address in Dns.GetHostAddresses(developmentProxyHost))
            {
                options.KnownProxies.Add(address);
            }
        }
        catch (System.Net.Sockets.SocketException exception)
        {
            Log.Warning(
                "Development proxy host {Host} could not be resolved ({Error}); trusting the private networks",
                developmentProxyHost,
                exception.Message);
        }

        foreach (var network in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16" })
        {
            options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        }

        return;
    }

    var knownProxyAddresses = builder.Configuration
        .GetSection("SipatOnline:ForwardedHeaders:KnownProxies")
        .Get<string[]>() ?? [];
    // Whole networks for a container reachable only through its proxy (Cloudflare Containers: 0.0.0.0/0 and ::/0).
    var knownNetworks = builder.Configuration
        .GetSection("SipatOnline:ForwardedHeaders:KnownNetworks")
        .Get<string[]>()?
        .Where(network => !string.IsNullOrWhiteSpace(network))
        .ToArray() ?? [];
    if (knownProxyAddresses.Length == 0 && knownNetworks.Length == 0)
    {
        throw new InvalidOperationException(
            "Configure SipatOnline:ForwardedHeaders:KnownProxies or SipatOnline:ForwardedHeaders:KnownNetworks " +
            "with at least one trusted forwarded-header proxy outside Development.");
    }

    foreach (var network in knownNetworks)
    {
        if (!System.Net.IPNetwork.TryParse(network, out var trustedNetwork))
        {
            throw new InvalidOperationException(
                $"The trusted forwarded-header network '{network}' is not a valid CIDR range.");
        }

        options.KnownIPNetworks.Add(trustedNetwork);
    }

    foreach (var address in knownProxyAddresses)
    {
        if (!IPAddress.TryParse(address, out var proxyAddress))
        {
            throw new InvalidOperationException(
                $"The trusted forwarded-header proxy address '{address}' is not a valid IP address.");
        }

        options.KnownProxies.Add(proxyAddress);
    }
});
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "__Host-SipatOnline.Antiforgery";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    // per address only as a flood guard: a whole factory signs in through one NAT address (see LoginAttemptLimiter)
    var perAddress = (builder.Configuration.GetSection(LoginRateLimitOptions.SectionName).Get<LoginRateLimitOptions>() ?? new LoginRateLimitOptions())
        .PerAddressPerMinute;
    options.AddPolicy(SessionEndpoints.SignInPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = perAddress,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
    options.AddPolicy(ClientErrorEndpoints.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 30,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    // one report per page left; a whole factory can share one address, so the limit is wider than the errors'
    options.AddPolicy(WebVitalsEndpoints.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 600,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
    SignupEndpoints.AddPolicies(options);
});
builder.Services.AddSipatInfrastructure(builder.Configuration);
builder.Services.AddTenancyModule(builder.Configuration);
builder.Services.AddLearningVideos(builder.Configuration);
builder.Services.AddLearningModule();
builder.Services.AddSipatsModule();
builder.Services.AddEngagementModule();
builder.Services.AddIdentityModule();
builder.Services.AddLightPictures(builder.Configuration);

var app = builder.Build();

if (args.Contains("--initialize-database", StringComparer.Ordinal))
{
    await using var scope = app.Services.CreateAsyncScope();
    var initializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await initializer.InitializeAsync(CancellationToken.None);
    return;
}

if (args.Contains("--copy-videos-to-r2", StringComparer.Ordinal))
{
    if (!string.Equals(builder.Configuration["SipatOnline:VideoStorage:Provider"], "R2", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Configure SipatOnline:VideoStorage:Provider=R2 antes de copiar.");
        Environment.ExitCode = 1;
        return;
    }

    await using var scope = app.Services.CreateAsyncScope();
    var source = new SipatOnline.Learning.Infrastructure.Videos.FilePlatformCourseVideoStorage(
        builder.Configuration["SipatOnline:PlatformCatalog:StoragePath"],
        app.Environment.IsDevelopment());
    var copier = new SipatOnline.Learning.Infrastructure.Videos.CatalogVideoCopier(
        scope.ServiceProvider.GetRequiredService<PlatformDbContext>(),
        source,
        scope.ServiceProvider.GetRequiredService<SipatOnline.Learning.Application.Catalog.IPlatformCourseVideoStorage>());
    var lines = await copier.CopyAllAsync(CancellationToken.None);
    foreach (var line in lines)
    {
        var mbps = line.Mbps.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        var heavy = line.TooHeavy ? "  PESADO" : string.Empty;
        Console.WriteLine(line.Status switch
        {
            SipatOnline.Learning.Infrastructure.Videos.CatalogVideoCopyStatus.Copied => $"copiado  {line.Title}  {mbps} Mbps{heavy}",
            SipatOnline.Learning.Infrastructure.Videos.CatalogVideoCopyStatus.SourceMissing => $"sem arquivo na origem  {line.Title}  {mbps} Mbps{heavy}",
            _ => $"falha ao copiar: {line.Error}  {line.Title}  {mbps} Mbps{heavy}"
        });
    }

    var copiedCount = lines.Count(line => line.Copied);
    var heavyCount = lines.Count(line => line.TooHeavy);
    Console.WriteLine($"{copiedCount} de {lines.Count} vídeos copiados; {heavyCount} acima de {SipatOnline.Learning.Infrastructure.Videos.CatalogVideoCopier.HeavyMbps:0.#} Mbps (PESADO).");
    Environment.ExitCode = copiedCount == lines.Count ? 0 : 1;
    return;
}

if (args.Contains("--convert-catalog-videos", StringComparer.Ordinal))
{
    var conversion = app.Services.GetRequiredService<SipatOnline.Learning.Infrastructure.Conversion.VideoConversionOptions>();
    if (!conversion.Enabled)
    {
        Console.WriteLine("Ligue SipatOnline:VideoConversion:Enabled antes de converter.");
        Environment.ExitCode = 1;
        return;
    }

    // Only queues: the running API converts them in the background, one at a time.
    await using var scope = app.Services.CreateAsyncScope();
    var queued = await scope.ServiceProvider
        .GetRequiredService<SipatOnline.Learning.Infrastructure.Conversion.VideoConversionProcessor>()
        .EnqueueMissingSd480Async(CancellationToken.None);
    Console.WriteLine($"{queued} vídeos na fila de conversão.");
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
// /health is asked over plain http inside the machine (the container's health check): it is never sent to https, which
// only logged "Failed to determine the https port for redirect" once per deploy. nginx already sends people to https.
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase),
    branch => branch.UseHttpsRedirection());
app.UseSerilogRequestLogging();
// right inside the request log: a request the person abandoned is logged as 499 (Information), not as a 500 error
app.UseMiddleware<ClientAbortMiddleware>();
app.UseRouting();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<PlatformCompanyContextMiddleware>();
app.UseMiddleware<TenantAuthorizationMiddleware>();
app.UseMiddleware<PartnerViewMiddleware>().UseMiddleware<PartnerGateMiddleware>().UseMiddleware<ClosedCompanyMiddleware>();
app.UseMiddleware<ObservabilityContextMiddleware>();
app.UseAuthorization();
app.UseMiddleware<ApiAntiforgeryMiddleware>();

app.MapSipatHealthChecks();
// Anonymous like /health: the Cloudflare Worker keeps the converter awake while this says busy.
app.MapGet("/health/conversion", (SipatOnline.Learning.Infrastructure.Conversion.VideoConversionActivity activity) =>
    Results.Ok(new { busy = activity.IsBusy }))
    .WithName("GetConversionHealth");
app.MapClientErrorEndpoints();
app.MapWebVitalsEndpoints();
app.MapPlatformEndpoints();
app.MapPlatformCourseCatalogEndpoints();
app.MapCourseCategoryEndpoints();
app.MapIdentityModuleEndpoints();
app.MapTrainingAudienceEndpoints();
app.MapTenancyEndpoints();
app.MapCertificateTemplateEndpoints();
app.MapSipatsEndpoints();
app.MapSipatPlanEndpoints();
app.MapSipatCatalogEndpoints();
app.MapTrainingEditorEndpoints();
app.MapCompanyVideoEndpoints();
app.MapVideoDetailsEndpoints();
app.MapGameExtrasEndpoints();
app.MapPlanSubjectEndpoints();
app.MapLearningEndpoints();
app.MapLearningEngagementEndpoints();
app.MapGameRankingEndpoints();
app.MapDrawEndpoints();
app.MapEngagementEndpoints();
app.MapLessonMediaEndpoints();
app.MapPlaybackQualityDashboardEndpoints();

app.Run();

public partial class Program;
