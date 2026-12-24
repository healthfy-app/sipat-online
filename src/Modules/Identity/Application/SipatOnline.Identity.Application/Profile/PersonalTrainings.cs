namespace SipatOnline.Identity.Application.Profile;

/// <summary>How much of the trainings the person went through, and what was kept of it.</summary>
/// <param name="Sorteios">The draws they were in.</param>
/// <param name="MedicoesDeVideo">The times the playing of a video was measured: its stops, the connection and the kind of device.</param>
public sealed record PersonalTrainings(
    int VideosComAndamento, int JogosEAtividades, int RespostasNosJogos, int Certificados, int Sorteios, int MedicoesDeVideo);
