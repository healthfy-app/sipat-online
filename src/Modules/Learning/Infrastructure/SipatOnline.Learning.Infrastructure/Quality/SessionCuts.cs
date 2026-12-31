using System.Globalization;
using SipatOnline.Learning.Application.Quality.Viewers;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Infrastructure.Quality;

/// <summary>The sessions behind one number of the quality page, told apart by the same words the number was added up by.</summary>
internal static class SessionCuts
{
    public static IQueryable<PlaybackQualitySessionEntity> In(this IQueryable<PlaybackQualitySessionEntity> sessions, SessionCut cut) =>
        sessions.With(cut.Trait, cut.Value).With(cut.Trouble);

    private static IQueryable<PlaybackQualitySessionEntity> With(this IQueryable<PlaybackQualitySessionEntity> sessions, SessionTrait? trait, string? value)
    {
        switch (trait)
        {
            case SessionTrait.Connection: return sessions.Where(item => (item.ConnectionType ?? "unknown").ToLower() == value);
            case SessionTrait.Device: return sessions.Where(item => item.Device.ToLower() == value);
            case SessionTrait.Quality: return sessions.Where(item => item.Quality == value);
            case SessionTrait.Delivery: return sessions.Where(item => item.Delivery == value);
            case SessionTrait.Day:
                var day = Number(value);
                return sessions.Where(item => item.DayPosition == day);
            case SessionTrait.Hour:
                var hour = Number(value);
                return sessions.Where(item => item.StartedAt.UtcDateTime.AddMinutes(item.TimezoneOffsetMinutes).Hour == hour);
            case SessionTrait.Video:
                var video = Guid.TryParse(value, out var id) ? id : Guid.Empty;
                return sessions.Where(item => (item.VideoId ?? item.LessonId) == video);
            default: return sessions;
        }
    }

    private static IQueryable<PlaybackQualitySessionEntity> With(this IQueryable<PlaybackQualitySessionEntity> sessions, PlaybackTrouble? trouble) => trouble switch
    {
        PlaybackTrouble.Stalled => sessions.Where(item => !item.NeverStarted && item.StallCount > 0),
        PlaybackTrouble.NeverStarted => sessions.Where(item => item.NeverStarted),
        _ => sessions,
    };

    private static int? Number(string? value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
