using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A mail server that keeps what it was handed, and fails when the test says so.</summary>
internal sealed class FakeMailPost : ISiteMailPost
{
    public bool IsOn { get; set; } = true;

    /// <summary>What every send fails with; null lets them through.</summary>
    public Exception? Failure { get; set; }

    /// <summary>What happens while the server has an e-mail in its hands, once.</summary>
    public Func<Task>? Meanwhile { get; set; }

    public List<(Guid Id, MailLetter Letter)> Sent { get; } = [];

    public async Task SendAsync(Guid id, MailLetter letter, CancellationToken cancellationToken)
    {
        if (Meanwhile is { } other)
        {
            Meanwhile = null;
            await other();
        }

        if (Failure is not null) throw Failure;
        Sent.Add((id, letter));
    }
}
