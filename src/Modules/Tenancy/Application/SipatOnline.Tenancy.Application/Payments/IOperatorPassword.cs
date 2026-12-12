namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>Asks the operator's password again before what an open session alone must not do.</summary>
public interface IOperatorPassword
{
    Task<bool> IsRightAsync(string? userId, string? password, CancellationToken cancellationToken);
}
