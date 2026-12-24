using SipatOnline.Infrastructure.Persistence.Engagement.Chat;
using SipatOnline.Infrastructure.Persistence.Identity.Profile;
using SipatOnline.Infrastructure.Persistence.Learning.Draws;
using SipatOnline.Infrastructure.Persistence.Learning.Games;
using SipatOnline.Infrastructure.Persistence.Learning.Participation;
using SipatOnline.IntegrationTests.Support;
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

namespace SipatOnline.IntegrationTests.Identity;

/// <summary>"Meus dados": the copy of what the platform keeps about whoever asks for it.</summary>
public sealed class PersonalDataApiTests
{
    private static readonly DateTimeOffset Moment = new(2026, 12, 21, 13, 0, 0, TimeSpan.Zero);

    [DockerFact]
    public async Task The_copy_brings_the_avatar_the_silence_the_answers_the_draws_and_the_measurements_of_whoever_asks()
    {
        await using var company = await TrainingAudienceScenario.StartAsync();
        var (ana, beto) = (await company.PersonAsync("ana"), await company.PersonAsync("beto"));
        await QueryAsync(company, db =>
        {
            db.UserAvatars.Add(new UserAvatarEntity { UserId = ana, TenantId = company.TenantId, Look = "capacete", UpdatedAt = Moment });
            db.ChatMutes.Add(new ChatMuteEntity { TenantId = company.TenantId, UserId = ana, MutedBy = beto, MutedAt = Moment, Reason = "sigiloso" });
            db.GameQuestionAnswers.AddRange(Answer(ana, 0), Answer(ana, 1), Answer(ana, 2), Answer(beto, 0));
            db.PrizeDrawEntries.AddRange(Entry(ana), Entry(ana), Entry(beto));
            db.PlaybackQualitySessions.AddRange(Measured(ana), Measured(beto));
            return db.SaveChangesAsync();
        });
        using var client = await company.SignInAsync("ana");

        var hers = await Get(client, "/api/privacy/my-data");

        var trainings = hers.GetProperty("treinamentos");
        Assert.True(hers.GetProperty("avatar").GetBoolean());
        Assert.Equal(Moment, hers.GetProperty("silenciadoNoChatEm").GetDateTimeOffset());
        Assert.DoesNotContain("sigiloso", hers.GetRawText());
        Assert.Equal((3, 2, 1), (trainings.GetProperty("respostasNosJogos").GetInt32(), trainings.GetProperty("sorteios").GetInt32(),
            trainings.GetProperty("medicoesDeVideo").GetInt32()));

        GameQuestionAnswerEntity Answer(Guid person, int question) => new()
        {
            TenantId = company.TenantId,
            ParticipantId = person,
            GameModuleId = company.TenantId,
            QuestionIndex = question,
            AnsweredAt = Moment
        };

        PrizeDrawEntryEntity Entry(Guid person) => new() { DrawId = Guid.NewGuid(), ParticipantId = person, TenantId = company.TenantId, Chances = 1 };

        PlaybackQualitySessionEntity Measured(Guid person) => new()
        {
            Id = Guid.NewGuid(),
            TenantId = company.TenantId,
            ParticipantId = person,
            StartedAt = Moment,
            ReceivedAt = Moment,
            Quality = "720p",
            Device = "Phone"
        };
    }
}
