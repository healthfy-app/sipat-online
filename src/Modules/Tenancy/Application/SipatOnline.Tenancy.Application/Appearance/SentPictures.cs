namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The pictures that came with a change of the look, already accepted: null for the one that did not come.</summary>
internal sealed record SentPictures(byte[]? Logo, byte[]? Banner, string? BannerContentType);
