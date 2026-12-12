namespace SipatOnline.BuildingBlocks.Application.Plans;

/// <summary>What the plans of the site tell apart: each is a thing a company may or may not do by itself.</summary>
public enum PlanFeature
{
    /// <summary>Build its own training: the grid of videos, the days, the names, the cover and who it is for.</summary>
    Grid,

    /// <summary>Its logo, colors and banner on the portal.</summary>
    Branding,

    /// <summary>Its own certificate.</summary>
    Certificate,

    /// <summary>Quizzes and games, and the ranking they make.</summary>
    Games,

    /// <summary>Videos of the company itself.</summary>
    Videos,

    /// <summary>The comments under the videos.</summary>
    Comments,

    /// <summary>The chat between its people.</summary>
    Chat
}
