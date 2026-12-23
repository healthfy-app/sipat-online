using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Tenancy.Domain.Letters;

/// <summary>How long each text of a letter to a company may be: whoever checks it and the table that keeps it go by the same.</summary>
public static class CompanyLetterLengths
{
    public const int CompanyName = 200;
    public const int To = QuoteRequestRules.EmailLength;
    public const int Subject = 150;
    public const int Text = 4_000;
    public const int Author = 100;
}
