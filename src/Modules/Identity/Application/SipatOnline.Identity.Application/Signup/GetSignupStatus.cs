using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>How the request of a device stands. The waiting screen asks with the receipt its own device drew; nothing else says who it is.</summary>
public sealed class GetSignupStatus(ITenantContext tenantContext, SignupReceipts receipts) : IUseCase<GetSignupStatusQuery, SignupReceipt>
{
    public async Task<Result<SignupReceipt>> HandleAsync(GetSignupStatusQuery query, CancellationToken cancellationToken) =>
        tenantContext.CurrentTenantId is { IsEmpty: false } tenant && SignupKey.ReceiptHash(query.Receipt) is { } hash
            && await receipts.ReceiptAsync(tenant, hash, cancellationToken) is { } receipt
            ? Result<SignupReceipt>.Success(receipt)
            : Result<SignupReceipt>.Failure(SignupErrors.ReceiptUnknown);
}
