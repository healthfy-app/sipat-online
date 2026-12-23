using SipatOnline.Tenancy.Application.Quotes;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A ceiling a test sets by hand: how many e-mails may still go, and to whom the ones given went.</summary>
internal sealed class FakeQuoteMailCeiling : IQuoteMailCeiling
{
    public int Left { get; set; } = int.MaxValue;

    public int NoticesLeft { get; set; } = int.MaxValue;

    public List<string> Taken { get; } = [];

    public bool TryTake(string mailbox)
    {
        if (Left <= 0) return false;
        Left--;
        Taken.Add(mailbox);
        return true;
    }

    public bool TryTakeNotice()
    {
        if (NoticesLeft <= 0) return false;
        NoticesLeft--;
        return true;
    }
}
