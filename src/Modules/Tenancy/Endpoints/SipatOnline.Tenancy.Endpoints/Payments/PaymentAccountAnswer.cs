using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Endpoints.Payments;

/// <summary>The account that charges for the site, as the operation's page reads it: never a secret, only the end of the key.</summary>
internal sealed record PaymentAccountAnswer(
    bool CanKeep,
    bool Connected,
    bool Test,
    string? KeyEnd,
    DateTimeOffset? ConnectedAt,
    PaymentWaysAnswer? Ways,
    DateTimeOffset? NoticeAt,
    DateTimeOffset? AnsweredAt,
    DateTimeOffset? ChargedAt,
    DateTimeOffset? FailedAt,
    string? Failure,
    bool Failing,
    PaymentStandingAnswer? Standing)
{
    public static PaymentAccountAnswer Of(PaymentAccountView view) => new(
        view.CanKeep,
        view.Connected,
        view.Test,
        view.KeyEnd,
        view.ConnectedAt,
        PaymentWaysAnswer.Of(view.Ways),
        view.Pulse?.NoticeAt,
        view.Pulse?.AnsweredAt,
        view.Pulse?.ChargedAt,
        view.Pulse?.LastFailedAt,
        view.Pulse?.LastFailure?.ToString(),
        Failing: view.Pulse is { IsFailing: true },
        PaymentStandingAnswer.Of(view.Standing));
}
