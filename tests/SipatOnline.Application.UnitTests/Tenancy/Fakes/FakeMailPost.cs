using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>A mail server that keeps what it was handed, and fails when the test says so.</summary>
internal sealed class FakeMailPost : ISiteMailPost
{
    public bool IsOn { get; set; } = true;

    /// <summary>What every send fails with; null lets them through.</summary>
    public Exception? Failure { get; set; }

    public List<(Guid Id, MailLetter Letter)> Sent { get; } = [];

    public Task SendAsync(Guid id, MailLetter letter, CancellationToken cancellationToken)
    {
        if (Failure is not null) return Task.FromException(Failure);
        Sent.Add((id, letter));
        return Task.CompletedTask;
    }
}
