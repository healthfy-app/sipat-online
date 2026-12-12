using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>One operator and one password.</summary>
internal sealed class FakeOperatorPassword : IOperatorPassword
{
    public const string Right = "senha-do-operador";

    public Task<bool> IsRightAsync(string? userId, string? password, CancellationToken cancellationToken) =>
        Task.FromResult(userId == FakeCurrentActor.Operator.UserId && password == Right);
}
