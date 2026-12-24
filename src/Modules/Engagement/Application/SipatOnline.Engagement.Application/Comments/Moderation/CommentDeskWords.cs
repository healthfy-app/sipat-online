namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>What the desks of the comments and of the likes call what is not there any more, or is not theirs to see.</summary>
public static class CommentDeskWords
{
    public const string VideoGone = "Vídeo removido";

    public const string TrainingGone = "Treinamento excluído";

    /// <summary>A training out of reach of who reads: it is not told which.</summary>
    public const string AnotherTraining = "Outro treinamento";

    /// <summary>Who removed a comment, to who may not know the name.</summary>
    public const string SomeoneOfTheModeration = "alguém da moderação";

    /// <summary>Why a person was silenced, when it was done from a comment of theirs.</summary>
    public const string MutedFromComment = "Silenciado a partir de um comentário";
}
