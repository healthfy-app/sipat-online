using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>A game of the demonstration.</summary>
public sealed record DemoGame(GamificationGameType Type, string Title, GameQuestion[] Questions, GameContent? Content = null);
