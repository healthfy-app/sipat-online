using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Market;

/// <summary>Why a company of the market is not kept as it was typed.</summary>
public static class MarketCompanyErrors
{
    public static DomainError NameInvalid { get; } =
        new("market.name.invalid", $"Escreva o nome da empresa, com até {MarketCompanyLengths.Name} letras.", ErrorKind.Validation);

    public static DomainError SizeInvalid { get; } = new("market.size.invalid", "Diga se a empresa é pequena, média ou de porte a confirmar.", ErrorKind.Validation);

    public static DomainError SourceInvalid { get; } =
        new("market.source.invalid", $"Escreva a referência: de onde veio a informação, com até {MarketCompanyLengths.Source} letras.", ErrorKind.Validation);

    public static DomainError SourceUrlInvalid { get; } =
        new("market.source_url.invalid", "O endereço da referência precisa começar com http ou https.", ErrorKind.Validation);

    public static DomainError TextTooLong { get; } = new("market.text.too_long",
        $"O contato tem até {MarketCompanyLengths.Contact} letras, o endereço, até {PlaceText.AddressLength}, e a observação, até {MarketCompanyLengths.Note}.",
        ErrorKind.Validation);

    public static DomainError FiguresInvalid { get; } =
        new("market.figures.invalid", "Confira os números da empresa: atividade, capital social, ano de abertura e funcionários.", ErrorKind.Validation);
}
