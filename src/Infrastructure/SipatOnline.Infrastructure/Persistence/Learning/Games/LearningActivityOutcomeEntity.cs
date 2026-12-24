namespace SipatOnline.Infrastructure.Persistence.Learning.Games;

public sealed class LearningActivityOutcomeEntity
{
    public Guid TenantId { get; set; }
    public Guid ParticipantId { get; set; }
    public Guid RevisionId { get; set; }
    public string ActivityId { get; set; } = "";
    public string Outcome { get; set; } = "";
    public DateTimeOffset RecordedAt { get; set; }
    /// <summary>The best points and stars made in the game (0 until one is played with the ranking in place).</summary>
    public int Score { get; set; }
    public int Stars { get; set; }
    /// <summary>The game that was played: the ranking counts it while that game is marked as counting.</summary>
    public Guid? GameModuleId { get; set; }
    /// <summary>What the participant said of the game when it ended: liked it, did not, or said nothing (null).</summary>
    public bool? Liked { get; set; }
}
