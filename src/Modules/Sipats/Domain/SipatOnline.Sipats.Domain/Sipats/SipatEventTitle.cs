using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Sipats.Domain.Sipats;

public sealed record SipatEventTitle
{
    public const int MaximumLength = 200;

    private SipatEventTitle(string value) => Value = value;

    public string Value { get; }

    public static Result<SipatEventTitle> Create(string? value)
    {
        var normalizedValue = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedValue))
        {
            return Result<SipatEventTitle>.Failure(SipatEventErrors.TitleRequired);
        }

        if (normalizedValue.Length > MaximumLength)
        {
            return Result<SipatEventTitle>.Failure(SipatEventErrors.TitleTooLong);
        }

        return Result<SipatEventTitle>.Success(new SipatEventTitle(normalizedValue));
    }
}
