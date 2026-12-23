using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Learning.Endpoints.Games;

/// <param name="ImageUrl">Where the picture is. The game keeps this address, and another picture gets another one.</param>
public sealed record GameImageResponse(string ImageUrl)
{
    public static GameImageResponse From(GameImage image) => new($"/api/game-images/{image.Id:D}");
}
