
namespace SipatOnline.Learning.Domain.Games;

/// <summary>How much a game may hold, how long its texts may be, and how many games one request may touch.</summary>
public static class GameLimits
{
    public const int MaximumTitleLength = 200;

    public const int MaximumQuestions = 50;
    public const int MaximumQuestionLength = 500;
    public const int MinimumOptions = 2;
    public const int MaximumOptions = 6;

    /// <summary>An option, a card, a pair, an item or a risk.</summary>
    public const int MaximumTextLength = 200;

    /// <summary>The "why" of a card.</summary>
    public const int MaximumReasonLength = 300;

    public const int MaximumImageAddressLength = 2000;

    /// <summary>The columns a picture is cut into for the puzzle.</summary>
    public const int MinimumColumns = 2;
    public const int MaximumColumns = 3;

    /// <summary>The pairs of the memory game, and the items to put in order.</summary>
    public const int MinimumPieces = 2;
    public const int MaximumPieces = 12;

    public const int MaximumRisks = 12;
    public const int MinimumCards = 3;
    public const int MaximumCards = 20;

    /// <summary>What is read at a glance: the name of a group, and the word missing in a sentence.</summary>
    public const int MaximumShortLength = 40;

    /// <summary>The groups of "Separa certo", the cards all of them may have, and how many are dealt in one try.</summary>
    public const int MinimumGroups = 2;
    public const int MaximumGroups = 4;
    public const int MaximumGroupCards = 60;
    public const int DealtCards = 16;

    /// <summary>The letters of a word on a board, how many words are hidden in one square and how many are guessed in one try.</summary>
    public const int MinimumLetters = 3;
    public const int MaximumLetters = 12;
    public const int HiddenWords = 8;
    public const int GuessedWords = 5;

    /// <summary>The games one request puts in a training or a video.</summary>
    public const int MaximumItems = 50;

    /// <summary>The games one request marks for the ranking.</summary>
    public const int MaximumMarked = 1000;
}
