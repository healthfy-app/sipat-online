using System.Globalization;
using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Infrastructure.Learning;

namespace SipatOnline.Identity.Infrastructure.Profile;

/// <summary>What the platform keeps about a person, as a document they can read and print. Made for the download and kept nowhere.</summary>
public sealed class PersonalDataPdf : IPersonalDataDocument
{
    private const double Width = 595, Height = 842, Margin = 48, Bottom = Height - 64, Column = Width - Margin * 2;
    private const string Family = "SipatCertificate";
    // Brasília has had no daylight saving time since 2019
    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    public byte[] Render(PersonalData data)
    {
        // sets the font resolver all the PDFs share
        if (GlobalFontSettings.FontResolver is null) _ = new CertificatePdfRenderer();
        using var document = new PdfDocument();
        document.Info.Title = "Meus dados - SIPAT Online";
        document.Info.Author = "SIPAT Online";
        var ink = new XSolidBrush(XColor.FromArgb(16, 45, 38));
        var green = new XSolidBrush(XColor.FromArgb(20, 105, 75));
        var muted = new XSolidBrush(XColor.FromArgb(90, 105, 100));
        var title = new XFont(Family, 24, XFontStyleEx.Bold);
        var heading = new XFont(Family, 14, XFontStyleEx.Bold);
        var text = new XFont(Family, 11);
        var strong = new XFont(Family, 11, XFontStyleEx.Bold);
        var small = new XFont(Family, 9);
        XGraphics? graphics = null;
        var y = 0d;

        void NewPage()
        {
            graphics?.Dispose();
            var page = document.AddPage();
            page.Width = XUnit.FromPoint(Width);
            page.Height = XUnit.FromPoint(Height);
            graphics = XGraphics.FromPdfPage(page);
            if (document.PageCount == 1)
            {
                PdfAccentGlyphs.Embed(graphics, Family);
                PdfAccentGlyphs.Embed(graphics, Family, bold: true);
            }

            graphics.DrawString($"SIPAT Online · Meus dados · página {document.PageCount}", small, muted,
                new XRect(Margin, Height - 44, Column, 14), XStringFormats.TopCenter);
            y = Margin;
        }

        void Write(string content, XFont font, XBrush brush, double x = Margin, double width = Column)
        {
            var lineHeight = font.GetHeight();
            foreach (var line in Wrap(graphics!, content, font, width))
            {
                if (y + lineHeight > Bottom) NewPage();
                graphics!.DrawString(line, font, brush, new XRect(x, y, width, lineHeight), XStringFormats.TopLeft);
                y += lineHeight;
            }
        }

        void Section(string name)
        {
            // a heading never stays alone at the foot of a page
            if (y + 80 > Bottom) NewPage();
            else y += 18;
            Write(name, heading, green);
            graphics!.DrawLine(new XPen(XColor.FromArgb(200, 214, 206), 0.6), Margin, y + 3, Margin + Column, y + 3);
            y += 10;
        }

        void Line(string label, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            if (y + 20 > Bottom) NewPage();
            graphics!.DrawString(label, text, muted, new XRect(Margin, y, 180, 16), XStringFormats.TopLeft);
            Write(value, strong, ink, Margin + 190, Column - 190);
            y += 4;
        }

        void Entry(string about, string body)
        {
            if (y + 34 > Bottom) NewPage();
            Write(about, small, muted);
            Write(body, text, ink);
            y += 8;
        }

        NewPage();
        Write("Meus dados", title, ink);
        Write("O que a SIPAT Online guarda sobre você.", text, muted);
        Write($"Gerado em {When(data.GeradoEm)}, horário de Brasília.", text, muted);

        Section("Cadastro");
        Line("Nome", data.Cadastro.Nome);
        Line("Empresa", data.Empresa);
        Line("Login", data.Cadastro.Login);
        Line("Matrícula", data.Cadastro.Matricula);
        Line("E-mail", data.Cadastro.Email);
        Line("Telefone", data.Cadastro.Telefone);
        Line("Unidade", data.Cadastro.Unidade);
        Line("Setor", data.Cadastro.Setor);
        if (data.Cadastro.Coordena is { } coordinated) Line("Coordena", string.Join(", ", coordinated));
        Line("Cadastrado em", When(data.Cadastro.CriadoEm));
        Line("Foto de perfil", data.FotoDePerfil ? "Sim" : "Não");

        Section("Treinamentos");
        Line("Vídeos com andamento", Number(data.Treinamentos.VideosComAndamento));
        Line("Jogos e atividades", Number(data.Treinamentos.JogosEAtividades));
        Line("Certificados", Number(data.Treinamentos.Certificados));
        Line("Vídeos curtidos", Number(data.CurtidasNosVideos.Quantidade));

        if (data.CurtidasNosVideos.Comentarios.Count > 0)
        {
            Section("O que você escreveu ao curtir");
            foreach (var like in data.CurtidasNosVideos.Comentarios)
                Entry(like.EscritoEm is { } at ? When(at) : "Sem data", like.Texto ?? "");
        }

        if (data.ComentariosNosVideos.Count > 0)
        {
            Section("Comentários nos vídeos");
            foreach (var comment in data.ComentariosNosVideos)
                Entry($"{When(comment.EnviadoEm)} · {comment.Video}{(comment.Removido ? " · removido" : "")}", comment.Texto);
        }

        if (data.PedidosDeAjuda.Count > 0)
        {
            Section("Ajuda e suporte");
            foreach (var message in data.PedidosDeAjuda)
                Entry($"{When(message.EnviadoEm)} · {message.Assunto}", message.Texto);
        }

        if (data.AvisoDoChatConfirmadoEm is not null || data.MensagensDoChat.Count > 0)
        {
            Section("Chat");
            if (data.AvisoDoChatConfirmadoEm is { } accepted) Line("Aviso confirmado em", When(accepted));
            foreach (var message in data.MensagensDoChat)
                Entry($"{When(message.EnviadaEm)}{(message.Removida ? " · removida" : "")}", message.Texto);
        }

        graphics!.Dispose();
        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    private static string When(DateTimeOffset at) => at.ToOffset(Brasilia).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>The lines of a text in a width: its own line breaks are kept, and a word wider than the line is broken.</summary>
    private static List<string> Wrap(XGraphics graphics, string content, XFont font, double width)
    {
        var lines = new List<string>();
        foreach (var paragraph in Readable(content).Split('\n'))
        {
            var line = "";
            foreach (var word in paragraph.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            {
                var candidate = line.Length == 0 ? word : $"{line} {word}";
                if (graphics.MeasureString(candidate, font).Width <= width) { line = candidate; continue; }
                if (line.Length > 0) { lines.Add(line); line = ""; }
                var elements = StringInfo.GetTextElementEnumerator(word);
                while (elements.MoveNext())
                {
                    var element = elements.GetTextElement();
                    if (line.Length > 0 && graphics.MeasureString(line + element, font).Width > width) { lines.Add(line); line = ""; }
                    line += element;
                }
            }

            lines.Add(line);
        }

        return lines;
    }

    /// <summary>The font has no emoji: one is said in words instead of leaving an empty box on the page.</summary>
    private static string Readable(string content)
    {
        var result = new StringBuilder(content.Length);
        var elements = StringInfo.GetTextElementEnumerator(content.ReplaceLineEndings("\n"));
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            var emoji = element.EnumerateRunes().Any(rune => rune.Value is >= 0x1F000 or (>= 0x2600 and <= 0x27BF) or 0xFE0F or 0x20E3);
            result.Append(emoji ? " (emoji) " : element);
        }

        return result.ToString();
    }
}
