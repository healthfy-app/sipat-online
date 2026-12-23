using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Domain.Letters;

namespace SipatOnline.Tenancy.Application;

/// <summary>Every refusal of the Tenancy use cases: its code, its message and the kind of answer it gets.</summary>
public static class TenancyErrors
{
    private const string CompanyNotFound = "A empresa não foi encontrada.";

    public static DomainError ListForbidden { get; } =
        new("tenant.provisioning.forbidden", "Você não tem permissão para consultar as empresas.", ErrorKind.Forbidden);

    public static DomainError ProvisionForbidden { get; } =
        new("tenant.provisioning.forbidden", "Você não tem permissão para cadastrar empresas.", ErrorKind.Forbidden);

    public static DomainError ActorRequired { get; } =
        new("tenant.provisioning.actor_required", "Não foi possível identificar o operador da plataforma.");

    public static DomainError KeyDuplicate { get; } =
        new("tenant.key.duplicate", "Já existe uma empresa com esse identificador.", ErrorKind.Conflict);

    public static DomainError PlanInvalid { get; } = new("tenant.plan.invalid", $"Escolha um plano válido: {PlanCatalog.Names}.");

    public static DomainError PlanForbidden { get; } =
        new("tenant.plan.forbidden", "Somente a operação pode alterar o plano de uma empresa.", ErrorKind.Forbidden);

    public static DomainError PlanNotFound { get; } = new("tenant.plan.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError PeopleLimitInvalid { get; } = new("tenant.people_limit.invalid",
        "O limite de acessos deve ser um número a partir de 1, ou ficar em branco para não ter limite.");

    public static DomainError PeopleLimitForbidden { get; } =
        new("tenant.people_limit.forbidden", "Somente a operação pode alterar o limite de acessos de uma empresa.", ErrorKind.Forbidden);

    public static DomainError PeopleLimitNotFound { get; } = new("tenant.people_limit.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError AccessForbidden { get; } =
        new("tenant.access.forbidden", "Somente a operação pode alterar o prazo de uso de uma empresa.", ErrorKind.Forbidden);

    public static DomainError AccessReasonTooLong { get; } =
        new("tenant.access.reason_too_long", "O motivo deve ter no máximo 200 caracteres.");

    public static DomainError AccessNotFound { get; } = new("tenant.access.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError Avatar3dForbidden { get; } =
        new("tenant.avatar_3d.forbidden", "Somente a operação pode ligar ou desligar o personagem 3D de uma empresa.", ErrorKind.Forbidden);

    public static DomainError Avatar3dNotFound { get; } = new("tenant.avatar_3d.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError DrawForbidden { get; } =
        new("tenant.draw.forbidden", "Somente a operação pode ligar ou desligar o sorteio de uma empresa.", ErrorKind.Forbidden);

    public static DomainError DrawNotFound { get; } = new("tenant.draw.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError FeaturesForbidden { get; } =
        new("tenant.features.forbidden", "Somente a operação pode ver as funcionalidades de uma empresa.", ErrorKind.Forbidden);

    public static DomainError FeaturesNotFound { get; } = new("tenant.features.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError DemoForbidden { get; } =
        new("tenant.demo.forbidden", "Somente a operação pode marcar uma empresa como demonstração.", ErrorKind.Forbidden);

    public static DomainError DemoNotFound { get; } = new("tenant.demo.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError CityForbidden { get; } =
        new("tenant.city.forbidden", "Somente a operação pode dizer em que cidade uma empresa fica.", ErrorKind.Forbidden);

    public static DomainError CityInvalid { get; } = new("tenant.city.invalid", "Escolha uma cidade da lista.", ErrorKind.Validation);

    public static DomainError CityNotFound { get; } = new("tenant.city.not_found", CompanyNotFound, ErrorKind.NotFound);

    public static DomainError StatusForbidden { get; } =
        new("tenant.status.forbidden", "Somente a operação pode inativar ou reativar uma empresa.", ErrorKind.Forbidden);

    public static DomainError StatusNotFound { get; } = new("tenant.status.not_found", CompanyNotFound, ErrorKind.NotFound);

    /// <summary>The company has no room for the people being added.</summary>
    /// <param name="told">Whether who is adding may know the numbers: they are the company's, not a unit's.</param>
    public static DomainError PeopleLimitReached(int limit, int room, bool told = true) =>
        new(CompanyPeopleLimit.ErrorCode, CompanyPeopleLimit.Message(limit, room, told), ErrorKind.Conflict);

    /// <summary>A refusal of the request's own checks, under the code and message the check gave it.</summary>
    public static DomainError Invalid(string code, string message) => new(code, message);

    public static DomainError CompanyContextRequired { get; } = new("tenant.context.required", "Não foi possível identificar a empresa.");

    public static DomainError BrandingForbidden { get; } =
        new("tenant.branding.forbidden", "Você não tem permissão para alterar a marca.", ErrorKind.Forbidden);

    public static DomainError BrandingNotFound { get; } =
        new("tenant.not_found", "A configuração da empresa não foi encontrada.", ErrorKind.NotFound);

    public static DomainError BrandingActorRequired { get; } =
        new("tenant.branding.actor_required", "Não foi possível identificar o administrador.");

    /// <summary>Logo and colors of its own are for the plans that have them.</summary>
    public static DomainError BrandingUnavailable { get; } = new(
        "tenant.branding.unavailable",
        $"Logo e cores da empresa estão disponíveis a partir do plano {PlanFeatures.From(PlanFeature.Branding)}.",
        ErrorKind.Forbidden);

    public static DomainError ImageNotFound { get; } = new("tenant.image.not_found", "A imagem não foi encontrada.", ErrorKind.NotFound);

    public static DomainError QuoteNameInvalid { get; } = new("quote.name.invalid", "Escreva o seu nome para receber o orçamento.");

    public static DomainError QuoteEmailInvalid { get; } = new("quote.email.invalid", "Escreva um e-mail válido para receber o orçamento.");

    public static DomainError QuoteInvalid { get; } =
        new("quote.invalid", "Não foi possível registrar este orçamento. Recarregue a página e tente de novo.");

    public static DomainError MarketForbidden { get; } =
        new("market.forbidden", "Somente a operação vê e escreve as empresas do mercado.", ErrorKind.Forbidden);

    public static DomainError MarketNotFound { get; } = new("market.not_found", "Empresa do mercado não encontrada.", ErrorKind.NotFound);

    public static DomainError MarketNameInvalid { get; } = new("market.name.invalid", "Escreva o nome da empresa, com até 200 letras.", ErrorKind.Validation);

    public static DomainError LetterForbidden { get; } = new("letter.forbidden", "Só a operação escreve para as empresas.", ErrorKind.Forbidden);
    public static DomainError LetterCompanyNotFound { get; } = new("letter.company.not_found", CompanyNotFound, ErrorKind.NotFound);
    public static DomainError LetterInvalid { get; } = new("letter.invalid", $"Escreva a mensagem, com até {CompanyLetterLengths.Text} letras.", ErrorKind.Validation);
    public static DomainError LetterEmailInvalid { get; } = new("letter.email.invalid", "Confira o e-mail: falta algo nele.", ErrorKind.Validation);
    public static DomainError LetterPhoneInvalid { get; } = new("letter.phone.invalid", "Confira o número do WhatsApp, com o DDD.", ErrorKind.Validation);
    public static DomainError LetterSubjectInvalid { get; } = new("letter.subject.invalid", $"Escreva o assunto, com até {CompanyLetterLengths.Subject} letras.", ErrorKind.Validation);
    public static DomainError LetterMailOff { get; } = new("letter.mail.off", "Este ambiente não tem o envio de e-mail ligado. A mensagem não saiu.", ErrorKind.Validation);
    public static DomainError MarketBatchInvalid { get; } = new("market.batch.invalid", $"Envie de 1 a {Market.MarketCompanyRules.Batch} empresas de cada vez.", ErrorKind.Validation);
    public static DomainError MarketFiguresInvalid { get; } =
        new("market.figures.invalid", "Confira os números da empresa: atividade, capital social, ano de abertura e funcionários.", ErrorKind.Validation);

    public static DomainError MarketSizeInvalid { get; } = new("market.size.invalid", "Diga se a empresa é pequena, média ou de porte a confirmar.", ErrorKind.Validation);

    public static DomainError MarketSourceInvalid { get; } =
        new("market.source.invalid", "Escreva a referência: de onde veio a informação, com até 500 letras.", ErrorKind.Validation);

    public static DomainError MarketSourceUrlInvalid { get; } =
        new("market.source_url.invalid", "O endereço da referência precisa começar com http ou https.", ErrorKind.Validation);

    public static DomainError MarketTextTooLong { get; } =
        new("market.text.too_long", "O contato tem até 200 letras e a observação, até 500.", ErrorKind.Validation);

    public static DomainError QuotesForbidden { get; } =
        new("quote.list.forbidden", "Somente a operação pode ver os pedidos de orçamento.", ErrorKind.Forbidden);
}
