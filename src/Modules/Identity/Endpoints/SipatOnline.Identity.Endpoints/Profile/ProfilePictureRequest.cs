namespace SipatOnline.Identity.Endpoints.Profile;

/// <summary>The picture, a JPEG, in base64.</summary>
public sealed record ProfilePictureRequest(string? PictureBase64);
