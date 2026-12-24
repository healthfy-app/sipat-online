namespace SipatOnline.Api.Endpoints.WebVitals;

/// <summary>What the panel says of each measure of the pages' speed.</summary>
internal static class WebVitalsWords
{
    public const string LargestPaint = "Maior elemento pintado (Largest Contentful Paint)";

    public const string FirstPaint = "Primeira pintura (First Contentful Paint)";

    public const string FirstByte = "Primeiro byte da página (Time to First Byte)";

    public const string Interaction = "Resposta ao toque ou clique (Interaction to Next Paint)";

    public const string LayoutShift = "Quanto a página pula enquanto carrega (Cumulative Layout Shift)";
}
