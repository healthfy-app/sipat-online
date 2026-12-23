using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Learning.Draws;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Draws;

/// <summary>A draw as its tables keep it, and back.</summary>
internal static class DrawRows
{
    /// <summary>The units of a draw are kept in one column, and so are the names of its prizes (one a line).</summary>
    private const char UnitSeparator = ',';
    private const char NameSeparator = '\n';

    public static PrizeDrawEntity New(PrizeDraw draw) => new()
    {
        Id = draw.Id,
        TenantId = draw.TenantId,
        SipatEventId = draw.SipatEventId,
        CreatedAt = draw.CreatedAt,
        CreatedBy = draw.CreatedBy,
    };

    /// <summary>Puts in the row what is chosen of a draw before it runs.</summary>
    public static void Choose(this PrizeDrawEntity row, PrizeDraw draw)
    {
        row.Mode = (int)draw.Mode;
        row.Rule = (int)draw.Rule;
        row.Chances = (int)draw.Chances;
        row.Prizes = draw.Prizes;
        row.UnitIds = string.Join(UnitSeparator, draw.UnitIds.Select(unit => unit.ToString("D")));
        row.PrizeNames = string.Join(NameSeparator, draw.PrizeNames);
        row.Status = (int)draw.Status;
        row.Name = draw.Name;
    }

    public static IEnumerable<PrizeDrawEntryEntity> Entries(Guid tenantId, Guid drawId, IEnumerable<DrawEntry> entries) =>
        entries.Select(entry => new PrizeDrawEntryEntity
        {
            DrawId = drawId,
            ParticipantId = entry.PersonId,
            TenantId = tenantId,
            UnitId = entry.UnitId,
            DaysDone = entry.DaysDone,
            Chances = entry.Chances,
        });

    public static IEnumerable<PrizeDrawPhotoEntity> Photos(PrizeDraw draw, IEnumerable<DrawPhoto> photos) =>
        photos.Select(photo => new PrizeDrawPhotoEntity
        {
            DrawId = draw.Id,
            Prize = photo.Prize,
            TenantId = draw.TenantId,
            Data = photo.Data,
            ContentType = photo.ContentType,
        });

    public static PrizeDrawPickEntity Pick(Guid tenantId, Guid drawId, DrawPick pick) => new()
    {
        DrawId = drawId,
        Order = pick.Order,
        TenantId = tenantId,
        Round = pick.Round,
        ParticipantId = pick.PersonId,
        Kind = (int)pick.Kind,
        At = pick.At,
        Ticket = pick.Ticket,
        Tickets = pick.Tickets,
        By = pick.By,
    };

    /// <param name="photos">The prizes that have a photo.</param>
    public static PrizeDraw Read(PrizeDrawEntity draw, IEnumerable<PrizeDrawEntryEntity> entries, IEnumerable<PrizeDrawPickEntity> picks, IEnumerable<int> photos) =>
        new(draw.Id, draw.TenantId, draw.SipatEventId, (DrawMode)draw.Mode, (DrawRule)draw.Rule, (DrawChances)draw.Chances, draw.Prizes,
            draw.UnitIds.Split(UnitSeparator, StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToArray(),
            (DrawStatus)draw.Status, draw.CreatedAt, draw.CreatedBy, draw.PublishedAt,
            entries.Select(Read).ToArray(),
            picks.OrderBy(pick => pick.Order).Select(Read).ToArray(),
            draw.PrizeNames.Split(NameSeparator, StringSplitOptions.RemoveEmptyEntries), draw.UrnCode, photos.Order().ToArray(), draw.Name, draw.DayId, draw.Time);

    public static DrawEntry Read(PrizeDrawEntryEntity entry) => new(entry.ParticipantId, entry.UnitId, entry.DaysDone, entry.Chances);

    private static DrawPick Read(PrizeDrawPickEntity pick) =>
        new(pick.Order, pick.Round, pick.ParticipantId, (DrawPickKind)pick.Kind, pick.At, pick.Ticket, pick.Tickets, pick.By);
}
