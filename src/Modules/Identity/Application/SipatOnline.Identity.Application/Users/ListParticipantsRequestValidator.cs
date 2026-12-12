using FluentValidation;

namespace SipatOnline.Identity.Application.Users;

public sealed class ListParticipantsRequestValidator : AbstractValidator<ListParticipantsRequest>
{
    /// <summary>The overview and the collaborators page read everyone: with 100 a page, 5000 people were 50 calls in a row.</summary>
    public const int MaximumLimit = 1000;

    public ListParticipantsRequestValidator()
    {
        RuleFor(request => request.Offset)
            .GreaterThanOrEqualTo(0)
            .WithErrorCode(IdentityErrors.InvalidParticipantPage.Code)
            .WithMessage(IdentityErrors.InvalidParticipantPage.Message);
        RuleFor(request => request.Limit)
            .InclusiveBetween(1, MaximumLimit)
            .WithErrorCode(IdentityErrors.InvalidParticipantPage.Code)
            .WithMessage(IdentityErrors.InvalidParticipantPage.Message);
    }
}
