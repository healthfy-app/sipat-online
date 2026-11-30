using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Infrastructure.Chat;

/// <summary>One file of a company's chat taken out by the operation: who, for whom, why, what period, and the hash of the file.</summary>
public sealed class ChatExportEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UnitId { get; set; }

    public bool AllGroups { get; set; }

    public DateOnly FromDate { get; set; }

    public DateOnly ToDate { get; set; }

    public string RequestedBy { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public int MessageCount { get; set; }

    /// <summary>SHA-256 of the exact file that was handed over: it proves later that the file was not changed.</summary>
    public string Sha256 { get; set; } = string.Empty;

    public Guid ExportedBy { get; set; }

    public DateTimeOffset ExportedAt { get; set; }
}

public sealed class ChatExportEntityConfiguration : IEntityTypeConfiguration<ChatExportEntity>
{
    public void Configure(EntityTypeBuilder<ChatExportEntity> builder)
    {
        builder.ToTable("Exports", "chat");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.RequestedBy).HasMaxLength(150).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(300).IsRequired();
        builder.Property(item => item.Sha256).HasMaxLength(64).IsRequired();
        builder.HasIndex(item => new { item.TenantId, item.ExportedAt });
    }
}

/// <param name="Group">"todos", "geral" or a unit's id.</param>
public sealed record ChatExportRequest(DateOnly From, DateOnly To, string? Group, string? RequestedBy, string? Reason, bool Preserve);

public sealed record ChatExportFile(byte[] Data, string Name, string Sha256);

public sealed record ChatExportLine(DateOnly From, DateOnly To, string RequestedBy, string Reason, int Messages, string Sha256, string ExportedBy, DateTimeOffset ExportedAt);

/// <summary>
/// The chat of a company as an Excel file, for an investigation. Only the operation takes it out, always for someone of
/// the company (the controller of the data) and for a stated reason; the file says nothing about who reported a message.
/// </summary>
public sealed class ChatExportService(PlatformDbContext db, ITenantContext tenantContext, ICurrentActor actor, IAuditTrail audit, TimeProvider clock)
{
    public const int MaximumMessages = 50_000;
    // the days are Brasília's, as people see them in the chat
    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    public async Task<Result<ChatExportFile>> ExportAsync(Guid companyId, ChatExportRequest request, CancellationToken token)
    {
        if (!IsOperation(out var operatorId)) return Failure<ChatExportFile>("chat.forbidden", "Somente a operação exporta o chat.");
        var requestedBy = request.RequestedBy?.Trim() ?? string.Empty;
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (requestedBy.Length is < 3 or > 150) return Failure<ChatExportFile>("chat.export.requester", "Diga quem da empresa pediu a exportação.");
        if (reason.Length is < 5 or > 300) return Failure<ChatExportFile>("chat.export.reason", "Diga o motivo da exportação (de 5 a 300 letras).");
        if (request.To < request.From) return Failure<ChatExportFile>("chat.export.period", "A data final vem antes da inicial.");
        if (request.To.DayNumber - request.From.DayNumber > 366) return Failure<ChatExportFile>("chat.export.period", "Exporte até um ano por vez.");
        var company = await db.Tenants.AsNoTracking().Where(item => item.Id == companyId).Select(item => new { item.Name, item.Key }).SingleOrDefaultAsync(token);
        if (company is null) return Failure<ChatExportFile>("chat.not_found", "A empresa não foi encontrada.");

        var units = await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == companyId).ToDictionaryAsync(item => item.Id, item => item.Name, token);
        var all = string.IsNullOrEmpty(request.Group) || request.Group == "todos";
        Guid? unit = null;
        if (!all && request.Group != ChatService.General)
        {
            if (!Guid.TryParse(request.Group, out var id) || !units.ContainsKey(id)) return Failure<ChatExportFile>("chat.not_found", "O grupo não foi encontrado.");
            unit = id;
        }

        var since = new DateTimeOffset(request.From.ToDateTime(TimeOnly.MinValue), Brasilia).ToUniversalTime();
        var until = new DateTimeOffset(request.To.AddDays(1).ToDateTime(TimeOnly.MinValue), Brasilia).ToUniversalTime();
        var query = db.ChatMessages.Where(item => item.TenantId == companyId && item.SentAt >= since && item.SentAt < until && (all || item.UnitId == unit));
        var count = await query.CountAsync(token);
        if (count == 0) return Failure<ChatExportFile>("chat.export.empty", "Não há mensagens nesse período.");
        if (count > MaximumMessages) return Failure<ChatExportFile>("chat.export.too_many", $"São {count} mensagens; escolha um período com até {MaximumMessages}.");

        var now = clock.GetUtcNow();
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        if (request.Preserve)
        {
            await query.Where(item => item.PreservedAt == null).ExecuteUpdateAsync(set => set
                .SetProperty(item => item.PreservedAt, now).SetProperty(item => item.PreservedReason, reason.Length > 200 ? reason.Substring(0, 200) : reason), token);
        }

        var rows = await query.AsNoTracking().OrderBy(item => item.Id).ToListAsync(token);
        var ids = rows.SelectMany(item => new[] { item.AuthorId, item.RemovedBy ?? Guid.Empty }).Append(operatorId).Distinct().ToArray();
        var people = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName, user.EmployeeIdentifier, user.TenantId }).ToDictionaryAsync(user => user.Id, token);
        string Person(Guid? id) => id is { } value && people.TryGetValue(value, out var person) ? person.TenantId is null ? ChatService.OperationName : person.DisplayName : string.Empty;
        string Moment(DateTimeOffset? at) => at?.ToOffset(Brasilia).ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty;
        var exportId = Guid.NewGuid();
        List<string[]> identification =
        [
            ["Exportação do chat", "SIPAT Online"],
            ["Número", exportId.ToString("D")],
            ["Empresa", company.Name],
            ["Grupo", all ? "Todos" : unit is { } chosen ? units[chosen] : "Geral"],
            ["Período (horário de Brasília)", $"{request.From:dd/MM/yyyy} a {request.To:dd/MM/yyyy}"],
            ["Mensagens", rows.Count.ToString(CultureInfo.InvariantCulture)],
            ["Pedido por", requestedBy],
            ["Motivo", reason],
            ["Exportado por", people.TryGetValue(operatorId, out var me) ? me.DisplayName : operatorId.ToString("D")],
            ["Exportado em (horário de Brasília)", Moment(now)],
            ["Integridade", "O código SHA-256 deste arquivo está registrado na tela de exportações da operação. Guarde o arquivo original sem abrir e salvar por cima: qualquer alteração muda o código."],
            ["Sigilo", "Contém dados pessoais. Entregue só a quem apura o caso e elimine quando não for mais necessário (LGPD, arts. 6º, 15 e 46)."]
        ];
        List<string[]> lines = [["Nº", "Data e hora (Brasília)", "Data e hora (UTC)", "Grupo", "Autor", "Login", "Mensagem", "Situação", "Removida em", "Removida por", "Motivo da remoção", "Preservada em"]];
        lines.AddRange(rows.Select(item => new[]
        {
            item.Id.ToString(CultureInfo.InvariantCulture), Moment(item.SentAt), item.SentAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
            item.UnitId is { } of ? units.GetValueOrDefault(of, "Unidade") : "Geral", Person(item.AuthorId),
            item.FromOperation || !people.TryGetValue(item.AuthorId, out var author) ? string.Empty : author.EmployeeIdentifier, item.Body,
            item.RemovedAt is not null ? "Removida" : item.HiddenAt is not null ? "Oculta, em análise" : "Visível", Moment(item.RemovedAt), Person(item.RemovedBy),
            item.RemovalReason ?? string.Empty, Moment(item.PreservedAt)
        }));
        var data = Workbook(("Identificação", [34, 90], identification), ("Mensagens", [8, 21, 25, 20, 30, 20, 80, 20, 21, 30, 30, 21], lines));
        var hash = Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        db.ChatExports.Add(new ChatExportEntity
        {
            Id = exportId,
            TenantId = companyId,
            UnitId = unit,
            AllGroups = all,
            FromDate = request.From,
            ToDate = request.To,
            RequestedBy = requestedBy,
            Reason = reason,
            MessageCount = rows.Count,
            Sha256 = hash,
            ExportedBy = operatorId,
            ExportedAt = now
        });
        await audit.WriteAsync(new AuditRecord(actor.UserId!, new TenantId(companyId), request.Preserve ? "chat.exported_and_preserved" : "chat.exported",
            "chat-export", exportId.ToString("D"), now), token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<ChatExportFile>.Success(new ChatExportFile(data, $"chat-{company.Key}-{request.From:yyyy-MM-dd}-a-{request.To:yyyy-MM-dd}.xlsx", hash));
    }

    public async Task<Result<IReadOnlyList<ChatExportLine>>> ListAsync(Guid companyId, CancellationToken token)
    {
        if (!IsOperation(out _)) return Failure<IReadOnlyList<ChatExportLine>>("chat.forbidden", "Somente a operação vê as exportações.");
        var rows = await db.ChatExports.AsNoTracking().Where(item => item.TenantId == companyId).OrderByDescending(item => item.ExportedAt).Take(100).ToListAsync(token);
        var ids = rows.Select(item => item.ExportedBy).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.DisplayName, token);
        return Result<IReadOnlyList<ChatExportLine>>.Success(rows.Select(item => new ChatExportLine(item.FromDate, item.ToDate, item.RequestedBy, item.Reason,
            item.MessageCount, item.Sha256, names.GetValueOrDefault(item.ExportedBy, "Operação"), item.ExportedAt)).ToArray());
    }

    /// <summary>The case is over: what was preserved in the company goes back to the normal time and is then deleted.</summary>
    public async Task<Result<bool>> ReleaseAsync(Guid companyId, DateOnly from, DateOnly to, CancellationToken token)
    {
        if (!IsOperation(out _)) return Failure<bool>("chat.forbidden", "Somente a operação encerra a preservação.");
        if (to < from) return Failure<bool>("chat.export.period", "A data final vem antes da inicial.");
        var since = new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue), Brasilia).ToUniversalTime();
        var until = new DateTimeOffset(to.AddDays(1).ToDateTime(TimeOnly.MinValue), Brasilia).ToUniversalTime();
        await using var transaction = await db.Database.BeginTransactionAsync(token);
        var count = await db.ChatMessages.Where(item => item.TenantId == companyId && item.PreservedAt != null && item.SentAt >= since && item.SentAt < until)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.PreservedAt, (DateTimeOffset?)null).SetProperty(item => item.PreservedReason, (string?)null), token);
        await audit.WriteAsync(new AuditRecord(actor.UserId!, new TenantId(companyId), "chat.preservation.released", "chat-messages",
            $"{from:yyyy-MM-dd} a {to:yyyy-MM-dd}: {count}", clock.GetUtcNow()), token);
        await db.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return Result<bool>.Success(true);
    }

    private bool IsOperation(out Guid id)
    {
        id = Guid.Empty;
        return actor.IsInRole(PlatformRoles.PlatformOperator) && tenantContext.CurrentTenantId is null && Guid.TryParse(actor.UserId, out id);
    }

    /// <summary>A plain .xlsx. Every cell is text, so a message that looks like a formula is never run by Excel.</summary>
    private static byte[] Workbook(params (string Name, int[] Widths, List<string[]> Rows)[] sheets)
    {
        const string head = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";
        const string main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        const string office = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        const string package = "http://schemas.openxmlformats.org/package/2006";
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            void Put(string path, string content)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
                writer.Write(head + content);
            }

            Put("[Content_Types].xml", $"<Types xmlns=\"{package}/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>{string.Concat(sheets.Select((_, i) => $"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"))}</Types>");
            Put("_rels/.rels", $"<Relationships xmlns=\"{package}/relationships\"><Relationship Id=\"rId1\" Type=\"{office}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Put("xl/workbook.xml", $"<workbook xmlns=\"{main}\" xmlns:r=\"{office}\"><sheets>{string.Concat(sheets.Select((sheet, i) => $"<sheet name=\"{sheet.Name}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>"))}</sheets></workbook>");
            Put("xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{package}/relationships\">{string.Concat(sheets.Select((_, i) => $"<Relationship Id=\"rId{i + 1}\" Type=\"{office}/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>"))}<Relationship Id=\"rId{sheets.Length + 1}\" Type=\"{office}/styles\" Target=\"styles.xml\"/></Relationships>");
            Put("xl/styles.xml", $"<styleSheet xmlns=\"{main}\"><fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts><fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills><borders count=\"1\"><border/></borders><cellStyleXfs count=\"1\"><xf/></cellStyleXfs><cellXfs count=\"2\"><xf applyAlignment=\"1\"><alignment vertical=\"top\" wrapText=\"1\"/></xf><xf fontId=\"1\" applyFont=\"1\"/></cellXfs></styleSheet>");
            for (var i = 0; i < sheets.Length; i++)
            {
                var sheet = new StringBuilder($"<worksheet xmlns=\"{main}\"><cols>");
                for (var c = 0; c < sheets[i].Widths.Length; c++)
                    sheet.Append(CultureInfo.InvariantCulture, $"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{sheets[i].Widths[c]}\" customWidth=\"1\"/>");
                sheet.Append("</cols><sheetData>");
                for (var r = 0; r < sheets[i].Rows.Count; r++)
                {
                    sheet.Append(CultureInfo.InvariantCulture, $"<row r=\"{r + 1}\">");
                    for (var c = 0; c < sheets[i].Rows[r].Length; c++)
                        sheet.Append(CultureInfo.InvariantCulture, $"<c r=\"{(char)('A' + c)}{r + 1}\" t=\"inlineStr\" s=\"{(r == 0 ? 1 : 0)}\"><is><t xml:space=\"preserve\">{Escape(sheets[i].Rows[r][c])}</t></is></c>");
                    sheet.Append("</row>");
                }

                Put($"xl/worksheets/sheet{i + 1}.xml", sheet.Append("</sheetData></worksheet>").ToString());
            }
        }

        return memory.ToArray();
    }

    /// <summary>Text as XML; a character XML does not accept becomes the replacement sign instead of breaking the file.</summary>
    private static string Escape(string text)
    {
        var clean = new StringBuilder(text.Length);
        foreach (var rune in text.EnumerateRunes())
            clean.Append(rune.Value is 0xFFFE or 0xFFFF || (rune.Value < 0x20 && rune.Value is not (9 or 10 or 13)) ? "�" : rune.ToString());
        return SecurityElement.Escape(clean.ToString());
    }

    private static Result<T> Failure<T>(string code, string message) where T : notnull => Result<T>.Failure(new DomainError(code, message));
}
