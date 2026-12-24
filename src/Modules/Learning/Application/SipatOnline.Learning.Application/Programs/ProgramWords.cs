using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>What the history says of the days of a training, in a few words.</summary>
public static class ProgramWords
{
    /// <summary>The name of a day nobody named, by its place.</summary>
    public static string UnnamedDay(int number) => $"Dia {number}";

    /// <summary>What was saved: "3 dias, 12 vídeos, 1 jogo".</summary>
    public static string Of(IReadOnlyList<ProgramDay> days) => string.Join(", ",
        Counted(days.Count, "dia", "dias"),
        Counted(days.Sum(day => day.VideoIds.Count), "vídeo", "vídeos"),
        Counted(days.Sum(day => day.GameIds.Count), "jogo", "jogos"));

    /// <summary>What putting them out did: "3 dias: 1 novo, 2 atualizados, 0 iguais".</summary>
    public static string Of(ProgramApplication done) => $"{Counted(done.Days, "dia", "dias")}: " + string.Join(", ",
        Counted(done.Created, "novo", "novos"), Counted(done.Updated, "atualizado", "atualizados"), Counted(done.Kept, "igual", "iguais"));

    private static string Counted(int count, string one, string many) => count == 1 ? $"1 {one}" : $"{count} {many}";
}
