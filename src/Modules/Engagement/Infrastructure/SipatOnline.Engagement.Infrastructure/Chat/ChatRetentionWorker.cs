using SipatOnline.Engagement.Infrastructure.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure.Help;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>Once a day, what the chat, the comments and the help kept longer than their time goes away for good, with its reports.</summary>
public sealed class ChatRetentionWorker(IServiceScopeFactory scopes, TimeProvider clock, ILogger<ChatRetentionWorker> logger) : BackgroundService
{
    public static readonly TimeSpan Kept = ChatStorage.Kept;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Yield();
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
                var count = await PurgeAsync(db, clock.GetUtcNow(), stoppingToken);
                if (count > 0) logger.LogInformation("{Count} chat messages past their time were deleted", count);
                var signups = await SipatOnline.Infrastructure.Signup.SignupRetention.PurgeAsync(db, clock.GetUtcNow(), stoppingToken);
                if (signups > 0) logger.LogInformation("{Count} signup requests past their time were deleted", signups);
                var comments = await CommentRetention.PurgeAsync(db, clock.GetUtcNow(), stoppingToken);
                if (comments > 0) logger.LogInformation("{Count} video comments past their time were deleted", comments);
                var help = await HelpRetention.PurgeAsync(db, clock.GetUtcNow(), stoppingToken);
                if (help > 0) logger.LogInformation("{Count} help requests past their time were deleted", help);
                var playback = await SipatOnline.Infrastructure.Learning.PlaybackRetention.PurgeAsync(db, clock.GetUtcNow(), stoppingToken);
                if (playback > 0) logger.LogInformation("{Count} playback sessions past their time were deleted", playback);
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // the database out of reach, or not migrated yet while the API starts: tried again later
                logger.LogWarning(exception, "The chat retention could not run");
                try { await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken); }
                catch (OperationCanceledException) { return; }
            }
        }
    }

    public static Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var limit = now - Kept;
        return db.ChatMessages.Where(item => item.SentAt < limit && item.PreservedAt == null).ExecuteDeleteAsync(token);
    }
}
