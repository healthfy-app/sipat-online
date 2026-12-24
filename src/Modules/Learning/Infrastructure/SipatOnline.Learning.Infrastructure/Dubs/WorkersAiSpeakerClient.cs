using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>Sends the speech of a video to Deepgram Nova-3 on Workers AI, which says who speaks each word.</summary>
public sealed class WorkersAiSpeakerClient(HttpClient http, VideoCaptionOptions account, VideoDubOptions options, TimeProvider clock)
{
    /// <summary>What is asked of the model goes in the address: the body is the sound itself.</summary>
    private const string Asking = "?diarize=true&language=pt-BR";

    /// <summary>
    /// Who speaks when. It throws when the words come without saying whose they are: a video in which nobody was told apart is
    /// not a video with one person.
    /// </summary>
    public async Task<IReadOnlyList<SpeakingTurn>> ListenAsync(string speechPath, CancellationToken cancellationToken)
    {
        await using var speech = File.OpenRead(speechPath);
        using var body = new StreamContent(speech);
        body.Headers.ContentType = new MediaTypeHeaderValue("audio/mpeg");
        using var response = await http.RunAsync(account, clock, options.PeopleModel + Asking, body, cancellationToken);

        var words = await WordsAsync(response, cancellationToken);
        var turns = words.Where(word => word.Speaker is not null).Select(word => new SpeakingTurn(word.Start, word.End, word.Speaker!.Value)).ToList();
        return turns.Count > 0 ? SpeakingTurn.Join(turns) : throw new WorkFailedException(CaptionEngineErrors.PeopleNotTold);
    }

    private static async Task<IEnumerable<Word>> WordsAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            var answer = await response.Content.ReadFromJsonAsync<Answer>(cancellationToken);
            return (answer?.Results ?? answer?.Inside?.Results)?.Channels?.FirstOrDefault()?.Alternatives?.FirstOrDefault()?.Words ?? [];
        }
        catch (JsonException exception)
        {
            throw new WorkFailedException(CaptionEngineErrors.PeopleNotTold, exception);
        }
    }

    /// <summary>What Deepgram answers, by itself or inside the envelope of the Cloudflare API.</summary>
    private sealed record Answer(
        [property: JsonPropertyName("result")] Answer? Inside,
        [property: JsonPropertyName("results")] Heard? Results);

    private sealed record Heard([property: JsonPropertyName("channels")] IReadOnlyList<Channel>? Channels);

    private sealed record Channel([property: JsonPropertyName("alternatives")] IReadOnlyList<Alternative>? Alternatives);

    private sealed record Alternative([property: JsonPropertyName("words")] IReadOnlyList<Word>? Words);

    private sealed record Word(
        [property: JsonPropertyName("start")] double Start,
        [property: JsonPropertyName("end")] double End,
        [property: JsonPropertyName("speaker")] int? Speaker);
}
