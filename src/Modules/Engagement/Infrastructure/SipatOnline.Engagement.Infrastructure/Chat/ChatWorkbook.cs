using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using SipatOnline.Engagement.Application.Chat.Platform;

namespace SipatOnline.Engagement.Infrastructure.Chat;

/// <summary>Writes the sheets of an export as an .xlsx, with nothing but the standard library.</summary>
public sealed class ChatWorkbook : IChatSpreadsheet
{
    /// <summary>A plain .xlsx. Every cell is text, so a message that looks like a formula is never run by Excel.</summary>
    public byte[] Write(params ChatSheet[] sheets)
    {
        const string head = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>";
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            StreamWriter Open(string path)
            {
                var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
                writer.Write(head);
                return writer;
            }

            void Put(string path, string content)
            {
                using var writer = Open(path);
                writer.Write(content);
            }

            Put("[Content_Types].xml", $"<Types xmlns=\"{SpreadsheetNamespaces.Package}/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>{string.Concat(sheets.Select((_, i) => $"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>"))}</Types>");
            Put("_rels/.rels", $"<Relationships xmlns=\"{SpreadsheetNamespaces.Package}/relationships\"><Relationship Id=\"rId1\" Type=\"{SpreadsheetNamespaces.Document}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Put("xl/workbook.xml", $"<workbook xmlns=\"{SpreadsheetNamespaces.Sheets}\" xmlns:r=\"{SpreadsheetNamespaces.Document}\"><sheets>{string.Concat(sheets.Select((sheet, i) => $"<sheet name=\"{sheet.Name}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>"))}</sheets></workbook>");
            Put("xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{SpreadsheetNamespaces.Package}/relationships\">{string.Concat(sheets.Select((_, i) => $"<Relationship Id=\"rId{i + 1}\" Type=\"{SpreadsheetNamespaces.Document}/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>"))}<Relationship Id=\"rId{sheets.Length + 1}\" Type=\"{SpreadsheetNamespaces.Document}/styles\" Target=\"styles.xml\"/></Relationships>");
            Put("xl/styles.xml", $"<styleSheet xmlns=\"{SpreadsheetNamespaces.Sheets}\"><fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font><font><b/><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts><fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills><borders count=\"1\"><border/></borders><cellStyleXfs count=\"1\"><xf/></cellStyleXfs><cellXfs count=\"2\"><xf applyAlignment=\"1\"><alignment vertical=\"top\" wrapText=\"1\"/></xf><xf fontId=\"1\" applyFont=\"1\"/></cellXfs></styleSheet>");
            for (var i = 0; i < sheets.Length; i++)
            {
                // written straight into the file: a year of messages is too much to hold as one text
                using var sheet = Open($"xl/worksheets/sheet{i + 1}.xml");
                sheet.Write($"<worksheet xmlns=\"{SpreadsheetNamespaces.Sheets}\"><cols>");
                for (var c = 0; c < sheets[i].Widths.Length; c++)
                    sheet.Write(string.Create(CultureInfo.InvariantCulture, $"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{sheets[i].Widths[c]}\" customWidth=\"1\"/>"));
                sheet.Write("</cols><sheetData>");
                for (var r = 0; r < sheets[i].Rows.Count; r++)
                {
                    sheet.Write(string.Create(CultureInfo.InvariantCulture, $"<row r=\"{r + 1}\">"));
                    for (var c = 0; c < sheets[i].Rows[r].Length; c++)
                        sheet.Write(string.Create(CultureInfo.InvariantCulture, $"<c r=\"{(char)('A' + c)}{r + 1}\" t=\"inlineStr\" s=\"{(r == 0 ? 1 : 0)}\"><is><t xml:space=\"preserve\">{Escape(sheets[i].Rows[r][c])}</t></is></c>"));
                    sheet.Write("</row>");
                }

                sheet.Write("</sheetData></worksheet>");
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
}
