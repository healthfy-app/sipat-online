using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>The prizes of a draw as sent: their names (as many prizes as names, when named) and the photo of each.</summary>
public static class DrawPrizes
{
    /// <summary>
    /// The names, the number of prizes and the photos. A photo is base64, or empty for none; <paramref name="kept"/> gives
    /// the photo a prize already had, by its place before, for a photo sent as <c>keep:N</c> (a new draw has none to keep).
    /// </summary>
    public static Result<(IReadOnlyList<string> Names, int Count, IReadOnlyList<DrawPhoto> Photos)> Read(
        IReadOnlyList<string>? prizeNames, int prizes, IReadOnlyList<string?>? prizePhotos, Func<int, DrawPhoto?>? kept = null)
    {
        var names = DrawRules.PrizeNames(prizeNames);
        if (names.Any(name => name.Length is 0 or > DrawRules.MaxPrizeName)) return Result<(IReadOnlyList<string>, int, IReadOnlyList<DrawPhoto>)>.Failure(DrawErrors.PrizeNameInvalid);
        var count = names.Count > 0 ? names.Count : prizes;
        if (count is < 1 or > DrawRules.MaxPrizes) return Result<(IReadOnlyList<string>, int, IReadOnlyList<DrawPhoto>)>.Failure(DrawErrors.PrizesInvalid);
        var photos = new List<DrawPhoto>();
        foreach (var (sent, index) in (prizePhotos ?? []).Select((sent, index) => (sent, index)))
        {
            if (string.IsNullOrWhiteSpace(sent)) continue;
            if (index >= count) return Result<(IReadOnlyList<string>, int, IReadOnlyList<DrawPhoto>)>.Failure(DrawErrors.PhotoInvalid);
            if (kept is not null && sent.StartsWith("keep:", StringComparison.Ordinal))
            {
                if (int.TryParse(sent.AsSpan(5), out var before) && kept(before) is { } old) photos.Add(old with { Prize = index + 1 });
                continue;
            }

            if (sent.Length > DrawRules.MaxPhotoBytes * 4 / 3 + 4) return Result<(IReadOnlyList<string>, int, IReadOnlyList<DrawPhoto>)>.Failure(DrawErrors.PhotoInvalid);
            byte[] data;
            try { data = Convert.FromBase64String(sent); }
            catch (FormatException) { return Result<(IReadOnlyList<string>, int, IReadOnlyList<DrawPhoto>)>.Failure(DrawErrors.PhotoInvalid); }
            if (data.Length > DrawRules.MaxPhotoBytes || DrawRules.PhotoType(data) is not { } type)
            {
                return Result<(IReadOnlyList<string>, int, IReadOnlyList<DrawPhoto>)>.Failure(DrawErrors.PhotoInvalid);
            }

            photos.Add(new DrawPhoto(index + 1, data, type));
        }

        return Result<(IReadOnlyList<string>, int, IReadOnlyList<DrawPhoto>)>.Success((names, count, photos));
    }
}
