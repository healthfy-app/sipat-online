using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>What the operation is told when the payment account cannot be read or changed.</summary>
public static class PaymentAccountErrors
{
    public static DomainError Forbidden { get; } =
        new("payment.account.forbidden", "Somente a operação pode ver e mudar a conta de pagamento.", ErrorKind.Forbidden);

    public static DomainError NoVault { get; } =
        new("payment.account.no_vault", "Este servidor ainda não tem a chave que protege as credenciais (PAYMENT_VAULT_KEY). Configure-a no deploy e tente de novo.", ErrorKind.Unavailable);

    public static DomainError PasswordWrong { get; } =
        new("payment.account.password", "A sua senha não confere. Digite a senha com que você entra na operação.");

    public static DomainError Invalid { get; } =
        new("payment.account.invalid", "Cole a chave de API inteira, como o Asaas mostrou ao criar. Ela começa com $aact_.");

    public static DomainError Refused { get; } =
        new("payment.account.refused", "O Asaas não aceitou esta chave. Confira se ela está ativa no painel ou crie outra.");

    public static DomainError NoAccount { get; } = new("payment.account.none", "Conecte a conta do Asaas antes de escolher as formas de pagamento.", ErrorKind.Conflict);

    public static DomainError NoWays { get; } =
        new("payment.ways.none", "Deixe ao menos uma forma de pagamento ligada. Para parar de cobrar pelo site, desconecte a conta.");

    public static DomainError TermInvalid { get; } =
        new("payment.ways.term", $"Escolha em quantos dias o boleto vence, de {PaymentWays.FewestDays} a {PaymentWays.MostDays}.");

    /// <summary>What is wrong with the ways to pay that were chosen, or null.</summary>
    public static DomainError? Of(PaymentWays ways) => !ways.HasAny ? NoWays : !ways.IsTerm ? TermInvalid : null;
}
