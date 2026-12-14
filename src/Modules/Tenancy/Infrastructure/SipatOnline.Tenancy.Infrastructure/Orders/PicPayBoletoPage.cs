using System.Text.Json.Serialization;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The answer that brings a page of the boletos, and which page of how many it is.</summary>
internal sealed record PicPayBoletoPage(IReadOnlyList<PicPayBoleto>? Data, [property: JsonPropertyName("_pagination")] PicPayBoletoPages? Pages);
