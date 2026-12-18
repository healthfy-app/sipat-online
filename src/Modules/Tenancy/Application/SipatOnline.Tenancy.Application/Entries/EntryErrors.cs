using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>What the operation is told when an entry or a payment cannot be changed.</summary>
public static class EntryErrors
{
    public static DomainError Forbidden { get; } =
        new("entry.forbidden", "Somente a operação pode ver e mudar as empresas pendentes.", ErrorKind.Forbidden);

    public static DomainError NotFound { get; } = new("entry.not_found", "Este pedido não está mais na lista. Atualize a página.", ErrorKind.NotFound);

    public static DomainError Invalid { get; } = new("entry.invalid", "Não foi possível entender a mudança. Atualize a página e tente de novo.");

    /// <summary>Somebody else of the operation, or the payment itself, changed it since it was read.</summary>
    public static DomainError Moved { get; } =
        new("entry.moved", "Este pedido acabou de mudar. Confira como ele está agora e tente de novo.", ErrorKind.Conflict);

    /// <summary>What the gateway confirmed is a fact: its next round would say it again.</summary>
    public static DomainError Confirmed { get; } =
        new("entry.payment.confirmed", "O Asaas confirmou este pagamento, então ele não volta a pendente. Se o dinheiro foi devolvido, marque como devolvido.", ErrorKind.Conflict);

    public static DomainError NeverPaid { get; } =
        new("entry.payment.never_paid", "Este pedido ainda não foi pago: não há o que devolver.", ErrorKind.Conflict);

    /// <summary>A renewal is of its company already, from the panel or joined before.</summary>
    public static DomainError JoinRenewal { get; } =
        new("entry.join.renewal", "Este pedido já é de uma empresa que existe.", ErrorKind.Conflict);

    public static DomainError JoinCompanyNotFound { get; } =
        new("entry.join.company_not_found", "Esta empresa não está mais aqui. Atualize a página.", ErrorKind.NotFound);

    /// <summary>A renewal never turns its company on: whoever turned it off decides that first.</summary>
    public static DomainError JoinCompanyInactive { get; } =
        new("entry.join.company_inactive", "Esta empresa está inativa. Reative a empresa antes de juntar o pedido a ela.", ErrorKind.Conflict);

    public static DomainError JoinRefunded { get; } =
        new("entry.join.refunded", "O dinheiro deste pedido foi devolvido: não há o que juntar.", ErrorKind.Conflict);

    public static DomainError JoinSameCompany { get; } =
        new("entry.join.same_company", "Esta é a empresa que o próprio pedido abriu.", ErrorKind.Conflict);
}
