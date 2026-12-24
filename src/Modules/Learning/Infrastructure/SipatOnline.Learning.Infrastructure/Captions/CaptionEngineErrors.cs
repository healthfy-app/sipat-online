namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>What the panel says when an engine of the subtitles and the dubs, or the sound it works on, fails.</summary>
internal static class CaptionEngineErrors
{
    public const string VideoGone = "O arquivo do vídeo não foi encontrado.";

    public const string SpokenUnreadable = "Não foi possível ler o áudio de uma das falas.";

    public const string NoSound = "A voz não devolveu áudio.";

    public const string PeopleNotTold = "O Workers AI não disse quem fala em cada parte do vídeo.";

    public const string SignsUnanswered = "O tradutor de Libras do governo (VLibras) não respondeu. Tente de novo mais tarde.";

    public const string TooSlow = "O Workers AI demorou demais para responder.";

    public const string Unreachable = "Não foi possível falar com o Workers AI.";

    public const string KeyRefused = "A chave do Workers AI foi recusada (token sem permissão ou expirado).";

    public static string Refused(int status) => $"O Workers AI recusou o pedido (código {status}).";

    /// <param name="sentence">The first sentence that did not come back, counted from 1.</param>
    public static string Incomplete(int sentence, int count) => $"A tradução voltou incompleta: falta a frase {sentence} de {count}.";
}
