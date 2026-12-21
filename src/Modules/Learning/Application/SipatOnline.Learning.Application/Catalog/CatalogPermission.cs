namespace SipatOnline.Learning.Application.Catalog;

/// <summary>
/// What a company's route may let it do in the operation's catalog, always on one thing: the id that goes with it in
/// <see cref="CatalogAccessGrant"/>.
/// </summary>
public enum CatalogPermission
{
    /// <summary>The name, the description and the cover of the company's own training (the course id).</summary>
    TrainingDetails,

    /// <summary>The lessons and the videos of the company's own training (the course id).</summary>
    TrainingGrid,

    /// <summary>The games between and inside the videos of the company's own training (the course id).</summary>
    TrainingActivities,

    /// <summary>Send videos as the company's own: a file, an upload in parts or a YouTube or Vimeo link (the company id).</summary>
    SendVideos,

    /// <summary>Delete one of the company's own videos (the video id).</summary>
    DeleteVideo,

    /// <summary>Watch one video in the training editor (the video id).</summary>
    WatchVideo,

    /// <summary>Make games of the company's own (the company id).</summary>
    MakeGames,

    /// <summary>Change or delete one game of the company's own (the game id).</summary>
    ChangeGame,
}
