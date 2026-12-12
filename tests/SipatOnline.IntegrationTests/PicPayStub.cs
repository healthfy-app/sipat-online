using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace SipatOnline.IntegrationTests;

/// <summary>PicPay as its documentation describes it, in memory: the charges it was asked for, and the state a test gives them.</summary>
internal sealed class PicPayStub : HttpMessageHandler
{
    public const string ClientId = "conta-de-teste";
    public const string ClientSecret = "segredo-de-teste";

    /// <summary>What was asked, as "POST charge/pix", with the body.</summary>
    public List<(string Call, JsonObject? Body)> Calls { get; } = [];

    public Dictionary<string, JsonObject> Charges { get; } = [];

    /// <summary>What everything but the sign-in answers, when it is down.</summary>
    public HttpStatusCode? Failure { get; set; }

    /// <summary>Makes the next charge and loses the answer on the way.</summary>
    public bool LoseAnswer { get; set; }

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

        if (path == "charge/pix")
        {
            var id = (string)body!["merchantChargeId"]!;
            if (Charges.ContainsKey(id)) return Json(new JsonObject { ["message"] = "merchantChargeId repetido", ["businessCode"] = "409" }, HttpStatusCode.BadRequest);
            var amount = (int)body["transactions"]![0]!["amount"]!;
            Charges[id] = new JsonObject
            {
                ["merchantChargeId"] = id,
                ["chargeStatus"] = "PRE_AUTHORIZED",
                ["amount"] = amount,
                ["originalAmount"] = amount,
                ["refundedAmount"] = 0,
                ["transactions"] = new JsonArray(new JsonObject { ["transactionStatus"] = "PENDING", ["pix"] = new JsonObject { ["qrCode"] = $"00020126-{id}" } }),
            };
            if (LoseAnswer) throw new HttpRequestException("connection reset");
            return Json(Charges[id]);
        }

        return Charges.TryGetValue(path.Split('/')[1], out var found) ? Json(found) : Json(new JsonObject(), HttpStatusCode.UnprocessableEntity);
    }

    private static HttpResponseMessage Json(JsonObject body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
}
