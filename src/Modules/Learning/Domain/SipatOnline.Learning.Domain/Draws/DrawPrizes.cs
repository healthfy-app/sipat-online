using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Draws;

/// <summary>The prizes of a draw: their names, when they were named, how many there are and the photo of each that has one.</summary>
public sealed record DrawPrizes(IReadOnlyList<string> Names, int Count, IReadOnlyList<DrawPhoto> Photos)
{
    public const int Maximum = 10;

    /// <summary>What a prize sends instead of a photo to stay with the one of a place before: this, and the place.</summary>
    private const string Keeps = "keep:";

    /// <summary>
    /// The prizes as sent: named, there are as many as names. A photo is base64, or empty for none; <paramref name="kept"/>
    /// gives the photo a prize already had, by its place before, for a photo sent as <c>keep:N</c> (a new draw has none to keep).
    /// </summary>
    public static Result<DrawPrizes> Read(
        IReadOnlyList<string>? prizeNames, int prizes, IReadOnlyList<string?>? prizePhotos, Func<int, DrawPhoto?>? kept = null)
    {
        var names = DrawNames.ReadPrizes(prizeNames);
        if (!names.IsSuccess) return names.Error;
        var count = names.Value.Count > 0 ? names.Value.Count : prizes;
        if (count is < 1 or > Maximum) return PrizeDrawErrors.PrizesInvalid;
        var photos = new List<DrawPhoto>();
        foreach (var (sent, index) in (prizePhotos ?? []).Select((sent, index) => (sent, index)))
        {
            if (string.IsNullOrWhiteSpace(sent)) continue;
            if (index >= count) return PrizeDrawErrors.PhotoInvalid;
            if (kept is not null && sent.StartsWith(Keeps, StringComparison.Ordinal))
            {
                if (int.TryParse(sent.AsSpan(Keeps.Length), out var before) && kept(before) is { } old) photos.Add(old with { Prize = index + 1 });
                continue;
            }

            if (DrawPhoto.Read(index + 1, sent) is not { } photo) return PrizeDrawErrors.PhotoInvalid;
            photos.Add(photo);
        }

        return Result<DrawPrizes>.Success(new DrawPrizes(names.Value, count, photos));
    }
}
