using System.Net;
using System.Text;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Captions.Work;
using SipatOnline.Learning.Domain.Dubs;
using SipatOnline.Learning.Infrastructure.Captions;
using SipatOnline.Learning.Infrastructure.Dubs;

namespace SipatOnline.IntegrationTests.Learning.Dubs;

/// <summary>Asking Workers AI who speaks in a sound, and reading what it answers.</summary>
public sealed class WorkersAiSpeakerClientTests : IDisposable
{
    private const string Heard =
        """
        {"metadata":{},"results":{"channels":[{"alternatives":[{"transcript":"oi tudo bem tudo","words":[
          {"word":"oi","start":0.4,"end":0.8,"confidence":0.9,"speaker":0,"speaker_confidence":0.7},
          {"word":"tudo","start":0.9,"end":1.2,"confidence":0.9,"speaker":0},
          {"word":"bem","start":1.2,"end":1.5,"confidence":0.9,"speaker":0},
          {"word":"tudo","start":1.9,"end":2.4,"confidence":0.9,"speaker":1}]}]}]}}
        """;

    private readonly string speech = Path.GetTempFileName();
    private readonly SaidBack answers = new();

    public WorkersAiSpeakerClientTests() => File.WriteAllText(speech, "the sound");

    public void Dispose() => File.Delete(speech);

    [Theory]
    [InlineData(Heard)]
    [InlineData("""{"success":true,"errors":[],"result":""" + Heard + "}")]
    public async Task The_words_of_each_person_become_turns_with_or_without_the_envelope(string answer)
    {
        answers.Body = answer;

        var turns = await Client.ListenAsync(speech, default);

        Assert.Equal([new SpeakingTurn(0.4, 1.5, 0), new SpeakingTurn(1.9, 2.4, 1)], turns);
        Assert.Equal("https://ai.test/accounts/acc/ai/run/@cf/deepgram/nova-3?diarize=true&language=pt-BR", answers.Asked);
        Assert.Equal(("audio/mpeg", "the sound"), answers.Sent);
    }

    [Theory]
    [InlineData("""{"results":{"channels":[{"alternatives":[{"words":[{"word":"oi","start":0.4,"end":0.8}]}]}]}}""")]
    [InlineData("""{"results":{"channels":[]}}""")]
    [InlineData("""{"result":"ok"}""")]
    [InlineData("null")]
    public async Task An_answer_that_does_not_say_who_speaks_is_a_failure_and_not_a_video_with_one_person(string answer)
    {
        answers.Body = answer;

        var failure = await Assert.ThrowsAsync<WorkFailedException>(() => Client.ListenAsync(speech, default));

        Assert.Equal("O Workers AI não disse quem fala em cada parte do vídeo.", failure.Message);
    }

    [Fact]
    public async Task With_the_allocation_of_the_day_gone_everything_waits_for_the_next()
    {
        (answers.Status, answers.Body) = (HttpStatusCode.TooManyRequests, """{"errors":[{"code":4006}]}""");

        Assert.True((await Assert.ThrowsAsync<EngineBusyException>(() => Client.ListenAsync(speech, default))).Daily);
    }

    private WorkersAiSpeakerClient Client => new(
        new HttpClient(answers), new VideoCaptionOptions { AccountId = "acc", ApiToken = "key", AccountsUrl = "https://ai.test/accounts" },
        new VideoDubOptions(), TimeProvider.System);

    /// <summary>Workers AI, saying what the test tells it to.</summary>
    private sealed class SaidBack : HttpMessageHandler
    {
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        public string Body { get; set; } = Heard;

        public string? Asked { get; private set; }

        public (string? Type, string Content) Sent { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked = request.RequestUri!.OriginalString;
            Sent = (request.Content!.Headers.ContentType?.MediaType, await request.Content.ReadAsStringAsync(cancellationToken));
            return new HttpResponseMessage(Status) { Content = new StringContent(Body, Encoding.UTF8, "application/json") };
        }
    }
}
