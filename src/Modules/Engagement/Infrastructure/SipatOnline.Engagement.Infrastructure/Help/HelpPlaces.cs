using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>Where a person was when they asked, said by its name.</summary>
public static class HelpPlaces
{
    /// <summary>
    /// Where the person was, by its name. The address comes from the browser, so only the ones of our own screens say
    /// something; a day of a training is said by its name, and only when it is of the company.
    /// </summary>
    public static async Task<string?> OfAsync(PlatformDbContext db, Guid tenant, string? address, CancellationToken token)
    {
        if (address is not { Length: > 0 and <= 300 } || address[0] != '/') return null;
        var parts = address.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is ["learning", "tracks", var track, ..] && Guid.TryParse(track, out var trackId))
        {
            var day = await (from item in db.LearningTracks.AsNoTracking()
                             join training in db.SipatEvents.AsNoTracking() on item.SipatEventId equals training.Id
                             where item.Id == trackId && item.TenantId == tenant
                             select new { Training = training.Title, Day = item.DayTitle ?? item.Title }).SingleOrDefaultAsync(token);
            return day is null ? null : HelpWords.Line($"{day.Training} › {day.Day}");
        }

        if (parts is ["admin", "treinamentos", var event_, ..] && Guid.TryParse(event_, out var eventId))
        {
            var title = await db.SipatEvents.AsNoTracking().Where(item => item.Id == eventId && item.TenantId == tenant).Select(item => item.Title).SingleOrDefaultAsync(token);
            return title is null ? null : HelpWords.Line($"Conteúdos › {title}");
        }

        return parts switch
        {
            ["learning"] or ["learning", "treinamentos", ..] => "Meus treinamentos",
            ["learning", "certificates"] => "Meus certificados",
            ["learning", "ranking"] or ["admin", "ranking"] => "Ranking dos jogos",
            ["perfil"] => "Meu perfil",
            ["admin", "dashboard"] => "Visão geral",
            ["admin", "treinamentos"] => "Conteúdos",
            ["admin", "videos"] => "Vídeos da empresa",
            ["admin", "learning"] => "Colaboradores",
            ["admin", "administracao"] => "Administração",
            ["admin", "autocadastro"] => "Autocadastro",
            ["admin", "comentarios"] => "Comentários",
            ["admin", "cadastro"] => "Unidades e setores",
            ["admin", "appearance"] => "Identidade visual",
            _ => null
        };
    }
}
