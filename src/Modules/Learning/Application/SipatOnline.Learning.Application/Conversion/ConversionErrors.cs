namespace SipatOnline.Learning.Application.Conversion;

/// <summary>What the library says about a video that was not converted.</summary>
public static class ConversionErrors
{
    public static readonly ConversionError OriginalGone = new("O arquivo enviado não foi encontrado para a conversão. Envie o vídeo de novo.");

    public static readonly ConversionError DeletedBefore = new("O vídeo foi excluído antes da conversão.");

    public static readonly ConversionError DeletedDuring = new("O vídeo foi excluído durante a conversão.");

    public static readonly ConversionError TooManyInterruptions = new("A conversão foi interrompida várias vezes. Envie o vídeo de novo.");

    public static readonly ConversionError TookTooLong =
        new("A conversão passou do tempo limite. Envie o vídeo de novo; se acontecer outra vez, tente um arquivo menor.");

    /// <summary>The converter refused the file, for the reason it gave.</summary>
    public static ConversionError NotConverted(string reason) =>
        new("Não foi possível converter este vídeo. Confira se o arquivo abre no seu computador e envie de novo.", reason);

    /// <summary>Something broke on our side: nothing is known to be wrong with the file.</summary>
    public static ConversionError Broke(Exception exception) =>
        new("A conversão parou por um problema do sistema. Envie o vídeo de novo em alguns minutos.", exception.Message);
}
