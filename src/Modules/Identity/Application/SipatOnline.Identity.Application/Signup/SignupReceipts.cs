using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// How the request of a device stands: waiting, with who it is and where; let in, with the account as it is now; or
/// refused, with nothing, which is also what a request becomes when its account was taken away.
/// </summary>
public sealed class SignupReceipts(ISignupRequestQueries requests)
{
    public async Task<SignupReceipt?> ReceiptAsync(TenantId tenant, string receiptHash, CancellationToken cancellationToken)
    {
        var request = await requests.RequestAsync(tenant, receiptHash, cancellationToken);
        if (request is null) return null;
        if (request.Status == SignupStatus.Pending)
        {
            var (unit, sector) = await requests.PlaceNamesAsync(request.UnitId, request.SectorId, cancellationToken);
            return new SignupReceipt(SignupReceipt.Pending, request.Login, request.Name, unit, sector);
        }

        var account = request.Status != SignupStatus.Approved ? null : await requests.ActiveAccountAsync(request.UserId, cancellationToken);
        if (account is null) return new SignupReceipt(SignupReceipt.Refused);
        var (accountUnit, accountSector) = await requests.PlaceNamesAsync(account.UnitId, account.SectorId, cancellationToken);
        return new SignupReceipt(SignupReceipt.Approved, account.Login, account.Name, accountUnit, accountSector);
    }
}
