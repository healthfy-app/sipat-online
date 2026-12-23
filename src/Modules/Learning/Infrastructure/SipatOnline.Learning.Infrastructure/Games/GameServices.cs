using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Learning.Application.CompanyGames;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Infrastructure.Subjects;

namespace SipatOnline.Learning.Infrastructure.Games;

/// <summary>The games: the operation's library, the ones a company makes for itself, and where each is played.</summary>
internal static class GameServices
{
    public static IServiceCollection AddGameLibrary(this IServiceCollection services)
    {
        services.AddScoped<IGameReads, EfGameReads>();
        services.AddScoped<IGameStore, EfGameStore>();
        services.AddScoped<IGamePlacements, EfGamePlacements>();
        services.AddScoped<IGameSubjectStore, EfGameSubjectStore>();
        services.AddScoped<IGameImages, EfGameImages>();
        services.AddScoped<CompanyGameLibrary>();
        services.AddScoped<CompanyGameDoor>();
        return services;
    }
}
