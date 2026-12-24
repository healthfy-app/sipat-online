namespace SipatOnline.BuildingBlocks.Application.Pictures;

/// <summary>Pictures made light to send: in WebP, and no wider than they are shown. What is stored never changes.</summary>
public interface ILightPictures
{
    /// <param name="hash">What tells this picture from every other: the same picture is converted once.</param>
    Task<LightVersion> GetAsync(string hash, byte[] data, int maximumWidth, CancellationToken cancellationToken);
}
