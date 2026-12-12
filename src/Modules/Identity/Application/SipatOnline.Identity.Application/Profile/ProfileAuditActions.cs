namespace SipatOnline.Identity.Application.Profile;

/// <summary>How the history of a company writes what someone did to their own profile, and what was done to it.</summary>
public static class ProfileAuditActions
{
    public const string PictureChanged = "profile.picture.changed";
    public const string PictureRemoved = "profile.picture.removed";

    /// <summary>Who administers the company, or a unit of it, took someone's picture down.</summary>
    public const string PictureTakenDown = "profile.picture.removed_by_moderation";

    /// <summary>The person read what the platform keeps about them (LGPD, art. 18).</summary>
    public const string DataExported = "privacy.my_data.exported";
}
