namespace SipatOnline.Learning.Application.Draws;

/// <summary>Where the photo of a prize is: who administrates the training and who takes it each ask a route of their own.</summary>
public static class DrawAddresses
{
    public const string Administration = "/api/admin/draws";

    public const string Participants = "/api/learning/draws";

    /// <param name="draws">Whose: <see cref="Administration"/> or <see cref="Participants"/>.</param>
    public static string Photo(string draws, Guid drawId, int prize) => $"{draws}/{drawId:D}/prizes/{prize}/photo";
}
