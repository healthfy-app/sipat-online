namespace SipatOnline.Learning.Endpoints.Activities;

public sealed record ActivityReactionRequest(bool? Liked, Guid? GameId = null);
