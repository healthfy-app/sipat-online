using System.Globalization;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;

namespace SipatOnline.Identity.Infrastructure.Profile;

/// <summary>What the platform keeps about a person, as a document they can read and print. Made for the download and kept nowhere.</summary>
public sealed class PersonalDataPdf : IPersonalDataDocument
{
    public byte[] Render(PersonalData data)
    {
        using var paper = new PersonalDataPaper("Meus dados - SIPAT Online", page => $"SIPAT Online · Meus dados · página {page}");
        paper.Title("Meus dados");
        paper.Note("O que a SIPAT Online guarda sobre você.");
        paper.Note($"Gerado em {When(data.GeradoEm)}, horário de Brasília.");
        Registration(paper, data);
        Trainings(paper, data);
        WhatWasSaidLiking(paper, data.CurtidasNosVideos.Comentarios);
        Comments(paper, data.ComentariosNosVideos);
        Help(paper, data.PedidosDeAjuda);
        Chat(paper, data);
        return paper.Save();
    }

    private static void Registration(PersonalDataPaper paper, PersonalData data)
    {
        paper.Section("Cadastro");
        paper.Line("Nome", data.Cadastro.Nome);
        paper.Line("Empresa", data.Empresa);
        paper.Line("Login", data.Cadastro.Login);
        paper.Line("Matrícula", data.Cadastro.Matricula);
        paper.Line("E-mail", data.Cadastro.Email);
        paper.Line("Telefone", data.Cadastro.Telefone);
        paper.Line("Unidade", data.Cadastro.Unidade);
        paper.Line("Setor", data.Cadastro.Setor);
        if (data.Cadastro.Coordena is { } coordinated) paper.Line("Coordena", string.Join(", ", coordinated));
        paper.Line("Cadastrado em", When(data.Cadastro.CriadoEm));
        paper.Line("Foto de perfil", data.FotoDePerfil ? "Sim" : "Não");
    }

    private static void Trainings(PersonalDataPaper paper, PersonalData data)
    {
        paper.Section("Treinamentos");
        paper.Line("Vídeos com andamento", Number(data.Treinamentos.VideosComAndamento));
        paper.Line("Jogos e atividades", Number(data.Treinamentos.JogosEAtividades));
        paper.Line("Certificados", Number(data.Treinamentos.Certificados));
        paper.Line("Vídeos curtidos", Number(data.CurtidasNosVideos.Quantidade));
    }

    private static void WhatWasSaidLiking(PersonalDataPaper paper, IReadOnlyList<PersonalLikeComment> likes)
    {
        if (likes.Count == 0) return;
        paper.Section("O que você escreveu ao curtir");
        foreach (var like in likes) paper.Entry(like.EscritoEm is { } at ? When(at) : "Sem data", like.Texto ?? "");
    }

    private static void Comments(PersonalDataPaper paper, IReadOnlyList<PersonalComment> comments)
    {
        if (comments.Count == 0) return;
        paper.Section("Comentários nos vídeos");
        foreach (var comment in comments)
            paper.Entry($"{When(comment.EnviadoEm)} · {comment.Video}{(comment.Removido ? " · removido" : "")}", comment.Texto);
    }

    private static void Help(PersonalDataPaper paper, IReadOnlyList<PersonalHelp> messages)
    {
        if (messages.Count == 0) return;
        paper.Section("Ajuda e suporte");
        foreach (var message in messages) paper.Entry($"{When(message.EnviadoEm)} · {message.Assunto}", message.Texto);
    }

    private static void Chat(PersonalDataPaper paper, PersonalData data)
    {
        if (data.AvisoDoChatConfirmadoEm is null && data.MensagensDoChat.Count == 0) return;
        paper.Section("Chat");
        if (data.AvisoDoChatConfirmadoEm is { } accepted) paper.Line("Aviso confirmado em", When(accepted));
        foreach (var message in data.MensagensDoChat)
            paper.Entry($"{When(message.EnviadaEm)}{(message.Removida ? " · removida" : "")}", message.Texto);
    }

    private static string When(DateTimeOffset at) => at.ToOffset(Brasilia.Offset).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
