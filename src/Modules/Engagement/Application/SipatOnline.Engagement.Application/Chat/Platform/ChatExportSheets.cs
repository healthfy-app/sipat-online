using System.Globalization;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Text;

namespace SipatOnline.Engagement.Application.Chat.Platform;

/// <summary>What an export file says: who, what, when and why on the first sheet, every message on the second.</summary>
public sealed class ChatExportSheets(ChatArchiveCompany company, IReadOnlyDictionary<Guid, ChatArchivePerson> people)
{
    public ChatSheet Identification(Guid exportId, string group, ChatPeriod period, int messages, ChatExportOrder order, Guid operatorId, DateTimeOffset now) =>
        new("Identificação", [34, 90],
        [
            ["Exportação do chat", "SIPAT Online"],
            ["Número", exportId.ToString("D")],
            ["Empresa", company.Name],
            ["Grupo", group],
            ["Período (horário de Brasília)", $"{period.From:dd/MM/yyyy} a {period.To:dd/MM/yyyy}"],
            ["Mensagens", messages.ToString(CultureInfo.InvariantCulture)],
            ["Pedido por", order.RequestedBy],
            ["Motivo", order.Reason],
            ["Exportado por", people.TryGetValue(operatorId, out var me) ? me.Name : operatorId.ToString("D")],
            ["Exportado em (horário de Brasília)", Moment(now)],
            ["Integridade", "O código SHA-256 deste arquivo está registrado na tela de exportações da operação. Guarde o arquivo original sem abrir e salvar por cima: qualquer alteração muda o código."],
            ["Sigilo", "Contém dados pessoais. Entregue só a quem apura o caso e elimine quando não for mais necessário (LGPD, arts. 6º, 15 e 46)."]
        ]);

    public ChatSheet Messages(IReadOnlyList<ChatArchiveRow> rows)
    {
        List<string[]> lines = [["Nº", "Data e hora (Brasília)", "Data e hora (UTC)", "Grupo", "Autor", "Login", "Mensagem", "Situação", "Removida em", "Removida por", "Motivo da remoção", "Preservada em"]];
        lines.AddRange(rows.Select(item => new[]
        {
            item.Id.ToString(CultureInfo.InvariantCulture), Moment(item.SentAt), item.SentAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
            item.UnitId is { } of ? company.Units.GetValueOrDefault(of, ChatGroups.UnitName) : ChatGroups.GeneralName, Person(item.AuthorId),
            item.FromOperation || !people.TryGetValue(item.AuthorId, out var author) ? string.Empty : author.Login ?? string.Empty, item.Body,
            item.RemovedAt is not null ? "Removida" : item.HiddenAt is not null ? "Oculta, em análise" : "Visível", Moment(item.RemovedAt), Person(item.RemovedBy),
            item.RemovalReason ?? string.Empty, Moment(item.PreservedAt)
        }));
        return new ChatSheet("Mensagens", [8, 21, 25, 20, 30, 20, 80, 20, 21, 30, 30, 21], lines);
    }

    private string Person(Guid? id) => id is { } value && people.TryGetValue(value, out var person)
        ? person.TenantId is null ? SpeakerNames.Operation : person.Name : string.Empty;

    private string Moment(DateTimeOffset? at) => at?.ToOffset(Brasilia.Offset).ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty;
}
