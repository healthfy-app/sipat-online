namespace SipatOnline.Learning.Application.Activities;

/// <param name="Liked">Liked it, did not, or took it back (null).</param>
public sealed record SaveActivityReactionCommand(Guid TrackId, string ActivityId, bool? Liked, Guid? GameId = null);
