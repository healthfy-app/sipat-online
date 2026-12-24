using System.Globalization;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>What a certificate says: who took part, of which company, in which training, when and for how long.</summary>
internal static class CertificateTextPdf
{
    private const double Gap = 14;

    /// <summary>Writes it from <paramref name="top"/> down and says where what comes under it starts.</summary>
    public static double Draw(CertificatePaper paper, ParticipationCertificate certificate, double top)
    {
        paper.Block(certificate.IsDemonstration ? "Certificado demonstrativo de" : "Certificado de", top, 26, 20);
        paper.Block("Participação", top + 24, 44, 34, bold: true);
        paper.Block("Este certificado reconhece que", top + 78, 18, 12, paper.Muted);
        // from the name down each line starts where the one above ended: a long name or company takes more lines and
        // pushes the rest, and even with every one at its tallest the last line stays above the footer
        var next = top + 98;
        next += paper.Block(certificate.ParticipantName, next, 80, 24, bold: true) + Gap;
        next += paper.Block($"da empresa {certificate.CompanyName}, participou do treinamento", next, 54, 12) + Gap;
        next += paper.Block(certificate.EventTitle, next, 66, 16, paper.Green, bold: true) + Gap;
        var period = Period(certificate.StartsAt, certificate.EndsAt);
        next += paper.Block($"{period}, com {Duration(certificate.DurationMilliseconds)} de conteúdo.", next, 18, 11, paper.Muted) + Gap;
        return next;
    }

    /// <summary>"Realizado em 10/11/2026" or "Realizado de 09/11/2026 a 13/11/2026", the dates as the certificate page shows them.</summary>
    private static string Period(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        var from = startsAt.UtcDateTime.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        // the end is kept as the exclusive UTC midnight after the last day: the certificate shows the last day
        var lastDay = endsAt > startsAt ? endsAt.AddTicks(-1) : startsAt;
        var to = lastDay.UtcDateTime.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        return from == to ? $"Realizado em {from}" : $"Realizado de {from} a {to}";
    }

    /// <summary>"8 min 50 s", "1 h 05 min", "45 s".</summary>
    private static string Duration(long milliseconds)
    {
        var duration = TimeSpan.FromMilliseconds(Math.Max(0, milliseconds));
        if (duration.TotalHours >= 1) return $"{(long)duration.TotalHours} h {duration.Minutes:00} min";
        if (duration.TotalMinutes >= 1) return duration.Seconds == 0 ? $"{duration.Minutes} min" : $"{duration.Minutes} min {duration.Seconds} s";
        return $"{Math.Max(1, (int)Math.Round(duration.TotalSeconds))} s";
    }
}
