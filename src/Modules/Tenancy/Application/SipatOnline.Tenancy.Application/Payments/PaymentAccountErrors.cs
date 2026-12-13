using SipatOnline.BuildingBlocks.Domain;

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
        new("payment.account.invalid", "Preencha o client_id, o client_secret e o token de notificação, como o PicPay mostra, sem espaços.");

    public static DomainError Refused { get; } =
        new("payment.account.refused", "O PicPay não aceitou essas credenciais. Confira se são do ambiente escolhido e se o Checkout está habilitado na conta.");

    public static DomainError NoAccount { get; } =
        new("payment.card.no_account", "Conecte a conta do PicPay antes de ligar o cartão.", ErrorKind.Conflict);

    /// <summary>The token of the card goes to every buyer's browser: a credential pasted there by mistake would be published.</summary>
    public static DomainError CardTokenIsSecret { get; } =
        new("payment.card.secret", "Este valor é uma credencial secreta da conta, e o token do cartão é público. Cole o token do checkout transparente (transparentToken).");

    public static DomainError BoletoInvalid { get; } =
        new("payment.boleto.invalid", "Cole o client_id e o client_secret da aba Boletos do painel do PicPay, sem espaços.");

    public static DomainError BoletoTermInvalid { get; } =
        new("payment.boleto.term", "Escolha em quantos dias o boleto vence, de 1 a 30.");

    public static DomainError BoletoRefused { get; } =
        new("payment.boleto.refused", "O PicPay não aceitou essas credenciais. Confira se são as da aba Boletos do painel: elas não são as mesmas do Checkout.");

    public static DomainError CardInvalid { get; } =
        new("payment.card.invalid", "Preencha o CNPJ da conta no PicPay, o token do checkout transparente, sem espaços, e em quantas vezes o site parcela, de 1 a 12.");
}
