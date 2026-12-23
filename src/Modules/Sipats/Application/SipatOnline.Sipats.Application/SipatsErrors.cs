using FluentValidation.Results;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Application;

/// <summary>Every refusal of the training use cases: its code, its message and the kind of answer it gets.</summary>
public static class SipatsErrors
{
    public static DomainError Forbidden { get; } =
        new("sipat.forbidden", "Você não tem permissão para gerenciar treinamentos.", ErrorKind.Forbidden);

    public static DomainError NotFound { get; } = new("sipat.not_found", "O treinamento não foi encontrado.", ErrorKind.NotFound);

    public static DomainError CompanyRequired { get; } = new("tenant.context.required", "Não foi possível identificar a empresa.");

    public static DomainError ActorRequired { get; } = new("sipat.actor.required", "Não foi possível identificar o administrador.");

    public static DomainError InvalidPage { get; } = new(
        "sipat.invalid_page",
        $"A paginação deve ter deslocamento não negativo e limite entre 1 e {PageRequest.MaximumLimit}.");

    /// <summary>A training is never born for everyone by accident: the whole company is said out loud.</summary>
    public static DomainError AudienceRequired { get; } =
        new("sipat.audience.required", "Diga para quem é o treinamento: a empresa inteira ou as unidades.");

    /// <summary>A coordinator makes a training for their own units only.</summary>
    public static DomainError AudienceOutOfReach { get; } =
        new("sipat.audience.reach", "Escolha só as unidades que você coordena.", ErrorKind.Forbidden);

    /// <summary>The first refusal of the request's own checks, under the code and message the check gave it.</summary>
    public static DomainError Invalid(ValidationResult validation) => new(validation.Errors[0].ErrorCode, validation.Errors[0].ErrorMessage);
}
