using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Quality;

/// <summary>Summary of one video playback session, sent by the browser. The limits are the server's input validation.</summary>
public sealed record PlaybackQualityReport(
    Guid Id,
    PlayedSession Session,
    PlaybackFlow Flow,
    PlaybackPicture Picture,
    PlaybackViewer Viewer,
    PlaybackDelivery Delivery)
{
    /// <summary>One value out of its limits refuses the whole report, whichever it is.</summary>
    public static Result<PlaybackQualityReport> Create(
        Guid id,
        PlayedSession session,
        PlaybackFlow flow,
        PlaybackPicture picture,
        PlaybackViewer viewer,
        PlaybackDelivery delivery,
        DateTimeOffset now) =>
        id != Guid.Empty && session.CanBeToldAt(now) && flow.IsPossible && picture.IsKnown && viewer.IsKnown && delivery.IsKnown
            ? Result<PlaybackQualityReport>.Success(new PlaybackQualityReport(
                id, session with { StartedAt = session.StartedAt.ToUniversalTime() }, flow, picture, viewer, delivery))
            : PlaybackQualityReportErrors.Invalid;
}
