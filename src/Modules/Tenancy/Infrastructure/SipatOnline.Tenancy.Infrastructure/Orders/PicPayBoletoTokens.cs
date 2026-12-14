using Microsoft.Extensions.Options;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The token of the account of the boletos, apart from the one of the Pix and the card.</summary>
public sealed class PicPayBoletoTokens(IOptions<PicPayOptions> options, TimeProvider clock) : PicPayTokens(options, clock);
