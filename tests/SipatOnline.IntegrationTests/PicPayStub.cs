using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace SipatOnline.IntegrationTests;

/// <summary>PicPay as its documentation describes it, in memory: the charges it was asked for, and the state a test gives them.</summary>
internal sealed class PicPayStub : HttpMessageHandler
{
    public const string ClientId = "conta-de-teste";
    public const string ClientSecret = "segredo-de-teste";

    /// <summary>The tokens of PicPay's sandbox that do not pay: the card the bank denies, and the one PicPay itself fails on.</summary>
    public const string DeniedToken = "card_t/BIChj63GkO650jVX0xSsIeRD03GxDY";
    public const string FailingToken = "card_t/CIChk54HlP760kWY1yTtJfSE14HyEZ";

    /// <summary>A token PicPay does not know, as one that ran out: the request is refused and no charge is made.</summary>
    public const string SpentToken = "card_t/esgotado";

    /// <summary>What was asked, as "POST charge/pix", with the body.</summary>
    public List<(string Call, JsonObject? Body)> Calls { get; } = [];

    public Dictionary<string, JsonObject> Charges { get; } = [];

    /// <summary>What everything but the sign-in answers, when it is down.</summary>
    public HttpStatusCode? Failure { get; set; }

    /// <summary>Makes the next charge and loses the answer on the way.</summary>
    public bool LoseAnswer { get; set; }

    /// <summary>What the bank says of the card it denies, in the words of the banks' own table.</summary>
    public string DeniedReason { get; set; } = "NÃO AUTORIZADA";

    /// <summary>How a denied card is answered: the documentation does not say whether with the charge or with a refusal of the request.</summary>
    public HttpStatusCode DeniedStatus { get; set; } = HttpStatusCode.OK;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? null : JsonNode.Parse(await request.Content.ReadAsStringAsync(cancellationToken))!.AsObject();
        if (request.RequestUri!.AbsolutePath == "/oauth2/token")
        {
            Calls.Add(("POST token", body));
            return (string?)body!["client_secret"] == ClientSecret
                ? Json(new JsonObject { ["access_token"] = "tok", ["expires_in"] = 300, ["token_type"] = "Bearer" })
                : Json(new JsonObject { ["message"] = "invalid_client" }, HttpStatusCode.Unauthorized);
        }

        Assert.Equal("Bearer tok", request.Headers.Authorization?.ToString());
        var path = request.RequestUri.AbsolutePath["/sandbox/v1/".Length..];
        Calls.Add(($"{request.Method} {path}", body));
        if (Failure is { } status) return Json(new JsonObject { ["message"] = "fora do ar" }, status);
        if (path is "charge/pix" or "charge/authorization")
        {
            var id = (string)body!["merchantChargeId"]!;
            if (Charges.ContainsKey(id)) return Json(new JsonObject { ["message"] = "merchantChargeId repetido", ["businessCode"] = "409" }, HttpStatusCode.BadRequest);
            return path == "charge/pix" ? Pix(id, body) : Card(id, body);
        }

        if (path.EndsWith("/refund", StringComparison.Ordinal) && Charges.TryGetValue(path.Split('/')[1], out var back))
            back["chargeStatus"] = (string?)back["chargeStatus"] == "PAID" ? "REFUNDED" : "CANCELED";
        return Charges.TryGetValue(path.Split('/')[1], out var found) ? Json(found) : Json(new JsonObject(), HttpStatusCode.UnprocessableEntity);
    }

    private HttpResponseMessage Pix(string id, JsonObject body)
    {
        Keep(id, body, "PRE_AUTHORIZED", new JsonObject { ["transactionStatus"] = "PENDING", ["pix"] = new JsonObject { ["qrCode"] = $"00020126-{id}" } });
        return Answer(id);
    }

    private HttpResponseMessage Card(string id, JsonObject body)
    {
        var token = (string)body["transactions"]![0]!["credit"]!["temporaryCardToken"]!;
        if (token == SpentToken) return Json(new JsonObject { ["message"] = "card token not found", ["businessCode"] = "422" }, HttpStatusCode.UnprocessableEntity);
        if (token == FailingToken) return Json(new JsonObject { ["message"] = "erro interno" }, HttpStatusCode.InternalServerError);
        if (token != DeniedToken)
        {
            Keep(id, body, "PAID", new JsonObject { ["transactionStatus"] = "PAID", ["credit"] = new JsonObject() });
            return Answer(id);
        }

        Keep(id, body, "DENIED", new JsonObject
        {
            ["transactionStatus"] = "DENIED",
            ["credit"] = new JsonObject { ["reasonCode"] = "51", ["reasonMessage"] = DeniedReason },
        });
        return DeniedStatus == HttpStatusCode.OK ? Answer(id) : Json(new JsonObject { ["message"] = "transação negada", ["businessCode"] = "DENIED" }, DeniedStatus);
    }

    private void Keep(string id, JsonObject body, string status, JsonObject transaction)
    {
        var amount = (int)body["transactions"]![0]!["amount"]!;
        Charges[id] = new JsonObject
        {
            ["merchantChargeId"] = id,
            ["chargeStatus"] = status,
            ["amount"] = amount,
            ["originalAmount"] = amount,
            ["refundedAmount"] = 0,
            ["transactions"] = new JsonArray(transaction),
        };
    }

    private HttpResponseMessage Answer(string id) => LoseAnswer ? throw new HttpRequestException("connection reset") : Json(Charges[id]);

    private static HttpResponseMessage Json(JsonObject body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
}
