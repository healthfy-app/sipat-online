namespace SipatOnline.Engagement.Domain.Help;

/// <summary>How much the help holds: the size of what is written, and how many requests and messages may pile up.</summary>
public static class HelpLimits
{
    /// <summary>
    /// How many days a request is kept after its last message: a year, so what was asked in one SIPAT is still there in the
    /// next. The privacy notice says it, so it is not a setting: it changes with the text.
    /// </summary>
    public const int KeptDays = 365;

    /// <summary>A message, as it is kept.</summary>
    public const int MaximumLength = 2000;

    /// <summary>The beginning of what was asked, shown in the lists.</summary>
    public const int ExcerptLength = 160;

    /// <summary>Where the person was, and what they were using.</summary>
    public const int ContextLength = 200;

    public const int QuestionLength = 200;

    public const int AnswerLength = 4000;

    /// <summary>How many requests a list shows at a time.</summary>
    public const int PageSize = 30;

    /// <summary>How many requests may wait at the same time: of a person, and of a company at the operation.</summary>
    public const int MaximumOfPerson = 5;

    public const int MaximumOfCompany = 20;

    /// <summary>How many messages a request may have before who asked has to open another one. Who answers still can, to end it.</summary>
    public const int MaximumMessages = 300;

    /// <summary>How many frequent questions there may be.</summary>
    public const int MaximumArticles = 300;
}
